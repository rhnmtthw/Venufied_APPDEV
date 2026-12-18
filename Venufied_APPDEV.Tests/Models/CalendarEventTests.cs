
using System.ComponentModel.DataAnnotations;
using Venufied_APPDEV.Models;
using Xunit;
using Assert = Xunit.Assert;

namespace Venufied_APPDEV.Tests.Models
{
    public class CalendarEventTests
    {
        // TEST 1: Check default property values
        [Fact]
        public void CalendarEvent_DefaultValues_ShouldBeCorrect()
        {
            // Arrange
            var calendarEvent = new CalendarEvent();

            // Act
            var id = calendarEvent.Id;
            var title = calendarEvent.Title;
            var blocksVenues = calendarEvent.BlocksVenues;
            var venueId = calendarEvent.VenueId;
            var venue = calendarEvent.Venue;

            // Assert
            Assert.Equal(0, id);
            Assert.Equal(string.Empty, title);
            Assert.True(blocksVenues);
            Assert.Null(venueId);
            Assert.Null(venue);
        }

        // TEST 2: Check valid CalendarEvent object
        [Fact]
        public void CalendarEvent_ValidData_ShouldPassValidation()
        {
            // Arrange
            var calendarEvent = new CalendarEvent
            {
                Id = 1,
                Title = "University Foundation Day",
                EventType = CalendarEventType.UniversityEvent,
                Description = "Annual university celebration.",
                StartDateTime = new DateTime(2026, 12, 20, 8, 0, 0),
                EndDateTime = new DateTime(2026, 12, 20, 17, 0, 0),
                BlocksVenues = true,
                VenueId = 1
            };

            // Act
            var results = ValidateModel(calendarEvent);

            // Assert
            Assert.Empty(results);
        }

        // TEST 3: Title should not be empty
        [Fact]
        public void CalendarEvent_EmptyTitle_ShouldFailValidation()
        {
            // Arrange
            var calendarEvent = new CalendarEvent
            {
                Title = "",
                EventType = CalendarEventType.Holiday,
                StartDateTime = DateTime.Now,
                EndDateTime = DateTime.Now.AddHours(2)
            };

            // Act
            var results = ValidateModel(calendarEvent);

            // Assert
            Assert.Contains(results, x => x.MemberNames.Contains(nameof(CalendarEvent.Title)));
        }

        // TEST 4: Title should not exceed 150 characters
        [Fact]
        public void CalendarEvent_TitleExceeds150Characters_ShouldFailValidation()
        {
            // Arrange
            var calendarEvent = new CalendarEvent
            {
                Title = new string('A', 151),
                EventType = CalendarEventType.Holiday,
                StartDateTime = DateTime.Now,
                EndDateTime = DateTime.Now.AddHours(2)
            };

            // Act
            var results = ValidateModel(calendarEvent);

            // Assert
            Assert.Contains(results, x => x.MemberNames.Contains(nameof(CalendarEvent.Title)));
        }

        // TEST 5: Description should not exceed 500 characters
        [Fact]
        public void CalendarEvent_DescriptionExceeds500Characters_ShouldFailValidation()
        {
            // Arrange
            var calendarEvent = new CalendarEvent
            {
                Title = "Christmas Holiday",
                EventType = CalendarEventType.Holiday,
                Description = new string('A', 501),
                StartDateTime = DateTime.Now,
                EndDateTime = DateTime.Now.AddHours(2)
            };

            // Act
            var results = ValidateModel(calendarEvent);

            // Assert
            Assert.Contains(results, x => x.MemberNames.Contains(nameof(CalendarEvent.Description)));
        }

        // TEST 6: Description can be null
        [Fact]
        public void CalendarEvent_NullDescription_ShouldPassValidation()
        {
            // Arrange
            var calendarEvent = new CalendarEvent
            {
                Title = "Christmas Holiday",
                EventType = CalendarEventType.Holiday,
                Description = null,
                StartDateTime = DateTime.Now,
                EndDateTime = DateTime.Now.AddHours(2)
            };

            // Act
            var results = ValidateModel(calendarEvent);

            // Assert
            Assert.Empty(results);
        }

        // TEST 7: Check CalendarEventType enum values
        [Fact]
        public void CalendarEvent_EventType_ShouldHaveCorrectValues()
        {
            // Arrange
            var holiday = CalendarEventType.Holiday;
            var universityEvent = CalendarEventType.UniversityEvent;

            // Act
            var holidayValue = (int)holiday;
            var universityEventValue = (int)universityEvent;

            // Assert
            Assert.Equal(1, holidayValue);
            Assert.Equal(2, universityEventValue);
        }

        // TEST 8: Check venue relationship
        [Fact]
        public void CalendarEvent_VenueRelationship_ShouldBeAssignedCorrectly()
        {
            // Arrange
            var calendarEvent = new CalendarEvent
            {
                Title = "University Event",
                EventType = CalendarEventType.UniversityEvent,
                StartDateTime = DateTime.Now,
                EndDateTime = DateTime.Now.AddHours(2),
                VenueId = 5
            };

            // Act
            var venueId = calendarEvent.VenueId;

            // Assert
            Assert.Equal(5, venueId);
            Assert.Null(calendarEvent.Venue);
        }

        // HELPER METHOD: Validate DataAnnotations
        private static List<ValidationResult> ValidateModel(object model)
        {
            var results = new List<ValidationResult>();

            var context = new ValidationContext(model);

            Validator.TryValidateObject(
                model,
                context,
                results,
                validateAllProperties: true
            );

            return results;
        }
    }
}
