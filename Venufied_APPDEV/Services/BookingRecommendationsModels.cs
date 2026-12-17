namespace Venufied_APPDEV.Services
{
    public class FreeTimeSlot
    {
        public DateTime Start { get; set; }
        public DateTime End { get; set; }

        // Ready-to-read label like "1:00 PM - 5:00 PM"
        public string DisplayRange => $"{Start:h:mm tt} - {End:h:mm tt}";
    }
    
    public class AlternativeVenueRecommendation
    {
        public int VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int Capacity { get; set; }
        public string? Amenity { get; set; }
        public decimal EstimatedFee { get; set; }
    }
    
    public class BookingConflictCheckResult
    {
        public bool HasApprovedConflict { get; set; }
        public bool HasPendingConflict { get; set; }
        public bool HasBlockingCalendarEvent { get; set; }

        public string? ConflictMessage { get; set; }

        public bool HasAnyConflict => HasApprovedConflict || HasPendingConflict || HasBlockingCalendarEvent;

        public List<FreeTimeSlot> SameVenueFreeSlots { get; set; } = new();
        public List<AlternativeVenueRecommendation> AlternativeVenues { get; set; } = new();
    }
}