using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Venufied_APPDEV.Services;
using Xunit;

namespace Venufied_APPDEV.Tests
{
    /// <summary>
    /// Unit tests for Services/BookingService.cs.
    ///
    /// Every test follows the same three steps (the "AAA" pattern):
    ///   Arrange - set up the objects and data the test needs
    ///   Act     - call the one method being tested
    ///   Assert  - check that the result is what we expect
    ///
    /// The database is an EF Core *in-memory* database, created fresh for each test,
    /// so the tests never touch SQL Server LocalDB and never affect each other.
    /// </summary>
    public class BookingServiceTests
    {
        // ------------------------------------------------------------------ helpers

        /// <summary>Creates an empty in-memory database with a unique name.</summary>
        private static ApplicationDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        /// <summary>
        /// A test venue with easy-to-check rates:
        /// day: 2,000 for the first 4 hours + 500 per extra hour;
        /// night: 3,000 for the first 4 hours + 750 per extra hour; capacity 100.
        /// </summary>
        private static Venue CreateVenue(bool allowsNightRental = true) => new Venue
        {
            Id = 1,
            Name = "Test Hall",
            Category = "Hall",
            Location = "Main Building",
            Capacity = 100,
            DayInitialFourHoursFee = 2000m,
            DayExtensionHourlyRate = 500m,
            NightInitialFourHoursFee = allowsNightRental ? 3000m : null,
            NightExtensionHourlyRate = allowsNightRental ? 750m : null
        };

        /// <summary>A booking for venue 1 with only the fields BookingService looks at.</summary>
        private static Booking CreateBooking(int id, DateTime start, DateTime end, BookingStatus status) => new Booking
        {
            Id = id,
            VenueId = 1,
            UserAccountId = 1,
            EventTitle = "Existing event",
            StartDateTime = start,
            EndDateTime = end,
            ExpectedAttendees = 50,
            Status = status
        };

        // A fixed weekday so the tests give the same result on any day they are run.
        private static readonly DateTime Day = new DateTime(2027, 1, 11);

        // ======================================================================
        //  CalculateEstimatedVenueFee - pure fee math, no database needed
        // ======================================================================

        [Fact]
        public void CalculateFee_FourHourDaytimeBooking_ChargesOnlyTheInitialBlock()
        {
            // Arrange
            var service = new BookingService(CreateContext());
            var venue = CreateVenue();

            // Act: 8:00 AM to 12:00 NN = exactly 4 hours
            var result = service.CalculateEstimatedVenueFee(venue, Day.AddHours(8), Day.AddHours(12));

            // Assert
            Assert.True(result.IsValid);
            Assert.Equal(2000m, result.EstimatedFee);
            Assert.Null(result.ErrorMessage);
        }

        [Theory]
        [InlineData(5.0, 2500)] // 1 extension hour  -> 2,000 + 1 x 500
        [InlineData(5.5, 3000)] // 1.5 hours rounds UP to 2 -> 2,000 + 2 x 500
        [InlineData(7.0, 3500)] // the maximum: 3 extension hours -> 2,000 + 3 x 500
        public void CalculateFee_DaytimeBookingOverFourHours_AddsExtensionHoursRoundedUp(double hours, int expectedFee)
        {
            var service = new BookingService(CreateContext());
            var venue = CreateVenue();
            var start = Day.AddHours(8);

            var result = service.CalculateEstimatedVenueFee(venue, start, start.AddHours(hours));

            Assert.True(result.IsValid);
            Assert.Equal((decimal)expectedFee, result.EstimatedFee);
        }

        [Fact]
        public void CalculateFee_MoreThanSevenHours_IsRejected()
        {
            var service = new BookingService(CreateContext());
            var start = Day.AddHours(8);

            var result = service.CalculateEstimatedVenueFee(CreateVenue(), start, start.AddHours(7.5));

            Assert.False(result.IsValid);
            Assert.Equal(0m, result.EstimatedFee);
            Assert.Contains("7 hours", result.ErrorMessage);
        }

        [Fact]
        public void CalculateFee_EndTimeBeforeStartTime_IsRejected()
        {
            var service = new BookingService(CreateContext());

            var result = service.CalculateEstimatedVenueFee(CreateVenue(), Day.AddHours(12), Day.AddHours(10));

            Assert.False(result.IsValid);
            Assert.Contains("End date and time must be after", result.ErrorMessage);
        }

        [Fact]
        public void CalculateFee_NightBooking_UsesNightRates()
        {
            var service = new BookingService(CreateContext());
            var start = Day.AddHours(20); // 8:00 PM counts as a night rental

            // 5 hours -> 3,000 night block + 1 x 750 night extension
            var result = service.CalculateEstimatedVenueFee(CreateVenue(), start, start.AddHours(5));

            Assert.True(result.IsValid);
            Assert.Equal(3750m, result.EstimatedFee);
        }

        [Fact]
        public void CalculateFee_NightBookingAtVenueWithoutNightRates_IsRejected()
        {
            var service = new BookingService(CreateContext());
            var venue = CreateVenue(allowsNightRental: false);
            var start = Day.AddHours(20);

            var result = service.CalculateEstimatedVenueFee(venue, start, start.AddHours(3));

            Assert.False(result.IsValid);
            Assert.Contains("not available for night rentals", result.ErrorMessage);
        }

        // ======================================================================
        //  EvaluateBookingWarningsAsync - reads bookings and calendar events
        // ======================================================================

        [Fact]
        public async Task Warnings_EmptySchedule_ReturnsNoWarnings()
        {
            var service = new BookingService(CreateContext());

            var result = await service.EvaluateBookingWarningsAsync(
                CreateVenue(), Day.AddHours(9), Day.AddHours(12), expectedAttendees: 50);

            Assert.False(result.HasScheduleConflict);
            Assert.False(result.HasCapacityWarning);
            Assert.Empty(result.WarningMessages);
        }

        [Theory]
        [InlineData(BookingStatus.Pending)]
        [InlineData(BookingStatus.Approved)]
        public async Task Warnings_OverlapsPendingOrApprovedBooking_FlagsScheduleConflict(BookingStatus existingStatus)
        {
            // Arrange: an existing booking from 9:00 to 12:00
            var context = CreateContext();
            context.Bookings.Add(CreateBooking(1, Day.AddHours(9), Day.AddHours(12), existingStatus));
            await context.SaveChangesAsync();
            var service = new BookingService(context);

            // Act: request 11:00 to 13:00, which overlaps by one hour
            var result = await service.EvaluateBookingWarningsAsync(
                CreateVenue(), Day.AddHours(11), Day.AddHours(13), expectedAttendees: 50);

            // Assert
            Assert.True(result.HasScheduleConflict);
            Assert.Contains(result.WarningMessages, m => m.StartsWith("Schedule warning"));
        }

        [Theory]
        [InlineData(BookingStatus.Rejected)]
        [InlineData(BookingStatus.Cancelled)]
        public async Task Warnings_OverlapsRejectedOrCancelledBooking_IsNotAConflict(BookingStatus existingStatus)
        {
            var context = CreateContext();
            context.Bookings.Add(CreateBooking(1, Day.AddHours(9), Day.AddHours(12), existingStatus));
            await context.SaveChangesAsync();
            var service = new BookingService(context);

            var result = await service.EvaluateBookingWarningsAsync(
                CreateVenue(), Day.AddHours(11), Day.AddHours(13), expectedAttendees: 50);

            Assert.False(result.HasScheduleConflict);
        }

        [Fact]
        public async Task Warnings_BackToBackBookings_AreNotAConflict()
        {
            // Existing booking ends at 12:00; the new one starts exactly at 12:00.
            var context = CreateContext();
            context.Bookings.Add(CreateBooking(1, Day.AddHours(9), Day.AddHours(12), BookingStatus.Approved));
            await context.SaveChangesAsync();
            var service = new BookingService(context);

            var result = await service.EvaluateBookingWarningsAsync(
                CreateVenue(), Day.AddHours(12), Day.AddHours(15), expectedAttendees: 50);

            Assert.False(result.HasScheduleConflict);
        }

        [Fact]
        public async Task Warnings_EditingABooking_DoesNotConflictWithItself()
        {
            // When FAMO or the owner edits booking #7, its own old time slot must be ignored.
            var context = CreateContext();
            context.Bookings.Add(CreateBooking(7, Day.AddHours(9), Day.AddHours(12), BookingStatus.Pending));
            await context.SaveChangesAsync();
            var service = new BookingService(context);

            var result = await service.EvaluateBookingWarningsAsync(
                CreateVenue(), Day.AddHours(10), Day.AddHours(13), expectedAttendees: 50, ignoreBookingId: 7);

            Assert.False(result.HasScheduleConflict);
        }

        [Fact]
        public async Task Warnings_CampusWideHolidayThatBlocksVenues_FlagsConflict()
        {
            var context = CreateContext();
            context.CalendarEvents.Add(new CalendarEvent
            {
                Id = 1,
                Title = "University Holiday",
                EventType = CalendarEventType.Holiday,
                StartDateTime = Day,
                EndDateTime = Day.AddDays(1),
                BlocksVenues = true,
                VenueId = null // null = applies to every venue
            });
            await context.SaveChangesAsync();
            var service = new BookingService(context);

            var result = await service.EvaluateBookingWarningsAsync(
                CreateVenue(), Day.AddHours(9), Day.AddHours(12), expectedAttendees: 50);

            Assert.True(result.HasScheduleConflict);
            Assert.Contains(result.WarningMessages, m => m.StartsWith("Calendar warning"));
        }

        [Fact]
        public async Task Warnings_EventThatDoesNotBlockVenues_IsIgnored()
        {
            var context = CreateContext();
            context.CalendarEvents.Add(new CalendarEvent
            {
                Id = 1,
                Title = "Foundation Week (venues stay open)",
                EventType = CalendarEventType.UniversityEvent,
                StartDateTime = Day,
                EndDateTime = Day.AddDays(1),
                BlocksVenues = false,
                VenueId = null
            });
            await context.SaveChangesAsync();
            var service = new BookingService(context);

            var result = await service.EvaluateBookingWarningsAsync(
                CreateVenue(), Day.AddHours(9), Day.AddHours(12), expectedAttendees: 50);

            Assert.False(result.HasScheduleConflict);
        }

        [Fact]
        public async Task Warnings_MoreAttendeesThanCapacity_FlagsCapacityWarning()
        {
            var service = new BookingService(CreateContext());

            // Test Hall holds 100 people; 150 are expected.
            var result = await service.EvaluateBookingWarningsAsync(
                CreateVenue(), Day.AddHours(9), Day.AddHours(12), expectedAttendees: 150);

            Assert.True(result.HasCapacityWarning);
            Assert.False(result.HasScheduleConflict);
            Assert.Contains(result.WarningMessages, m => m.Contains("(150)") && m.Contains("(100)"));
        }
    }
}
