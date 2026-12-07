using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;

        public BookingService(ApplicationDbContext context)
        {
            _context = context;
        }

        public (bool IsValid, decimal EstimatedFee, string? ErrorMessage) CalculateEstimatedVenueFee(
            Venue venue, DateTime start, DateTime end)
        {
            double totalHours = (end - start).TotalHours;

            if (totalHours <= 0)
            {
                return (false, 0, "End date and time must be after the start date and time.");
            }

            if (totalHours > 7)
            {
                return (false, 0, "PUP venue rentals are limited to a 4-hour initial block plus a maximum of 3 extension hours (7 hours total).");
            }

            // Night rentals start at 8:00 PM (20:00 in 24-hour time)
            bool isNightRental = start.Hour >= 20;

            decimal initialFee;
            decimal extensionRate;

            if (isNightRental)
            {
                if (venue.NightInitialFourHoursFee == null || venue.NightExtensionHourlyRate == null)
                {
                    return (false, 0, "This venue is not available for night rentals (8:00 PM - 12:00 MN).");
                }

                initialFee = venue.NightInitialFourHoursFee.Value;
                extensionRate = venue.NightExtensionHourlyRate.Value;
            }
            else
            {
                initialFee = venue.DayInitialFourHoursFee;
                extensionRate = venue.DayExtensionHourlyRate;
            }

            int extensionHours = 0;
            if (totalHours > 4)
            {
                extensionHours = (int)Math.Ceiling(totalHours - 4);
            }

            decimal estimatedFee = initialFee + (extensionHours * extensionRate);

            return (true, estimatedFee, null);
        }

        public async Task<(bool HasScheduleConflict, bool HasCapacityWarning, List<string> WarningMessages)> EvaluateBookingWarningsAsync(
            Venue venue, DateTime start, DateTime end, int expectedAttendees, int? ignoreBookingId = null)
        {
            var warnings = new List<string>();
            bool hasScheduleConflict = false;

            // 1. Check overlapping Pending or Approved bookings for the same venue
            var overlappingBookings = await _context.Bookings
                .Where(b => b.VenueId == venue.Id
                    && (ignoreBookingId == null || b.Id != ignoreBookingId.Value)
                    && (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Approved)
                    && b.StartDateTime < end
                    && b.EndDateTime > start)
                .ToListAsync();

            if (overlappingBookings.Any())
            {
                hasScheduleConflict = true;
                warnings.Add("Schedule warning: Another pending or approved booking overlaps this time slot for this venue.");
            }

            // 2. Check CalendarEvents (holidays/university events) that block venues
            var blockingEvents = await _context.CalendarEvents
                .Where(c => c.BlocksVenues
                    && (c.VenueId == null || c.VenueId == venue.Id)
                    && c.StartDateTime < end
                    && c.EndDateTime > start)
                    .ToListAsync();

            if (blockingEvents.Any())
            {
                hasScheduleConflict = true;
                warnings.Add("Calendar warning: A holiday or university event with venue blocking overlaps this schedule.");
            }

            // 3. Check if expected attendees exceed venue capacity
            bool hasCapacityWarning = expectedAttendees > venue.Capacity;
            if (hasCapacityWarning)
            {
                warnings.Add($"Capacity warning: Expected attendees ({expectedAttendees}) exceed {venue.Name}'s capacity ({venue.Capacity}).");
            }

            return (hasScheduleConflict, hasCapacityWarning, warnings);
        }
    }
}