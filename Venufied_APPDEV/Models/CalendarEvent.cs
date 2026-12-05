using System.ComponentModel.DataAnnotations;

namespace Venufied_APPDEV.Models
{
    public enum CalendarEventType
    {
        Holiday = 1,
        UniversityEvent = 2
    }

    public class CalendarEvent
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public CalendarEventType EventType { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        public DateTime StartDateTime { get; set; }

        [Required]
        public DateTime EndDateTime { get; set; }

        public bool BlocksVenues { get; set; } = true;

        public int? VenueId { get; set; }
        public Venue? Venue { get; set; }
    }
}