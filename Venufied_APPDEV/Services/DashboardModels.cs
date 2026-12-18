using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    // Named filters the dashboard links use on the Bookings page (?queue=...)
    public enum BookingQueue
    {
        ToAssess = 1,
        ToVerifyPayment = 2,
        ToConfirm = 3,
        Conflicts = 4,
        Active = 5,
        ConfirmedThisWeek = 6,
        FeesThisMonth = 7
    }

    // Everything the FAMO dashboard shows. Numbers only; the details live in Bookings
    public class DashboardSummary
    {
        public int ToAssessCount { get; set; }
        public int ToVerifyPaymentCount { get; set; }
        public int ToConfirmCount { get; set; }

        // Number of overlapping groups (slots), not the number of bookings in them
        public int ConflictSlotCount { get; set; }

        public int ConfirmedThisWeekCount { get; set; }
        public decimal FeesThisMonth { get; set; }

        public DateTime WeekStart { get; set; }
        public DateTime MonthStart { get; set; }

        public List<VenueActivityRow> TopVenues { get; set; } = new();
    }

    public class VenueActivityRow
    {
        public int VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public int ActiveCount { get; set; }
        public int ConflictSlotCount { get; set; }
    }

    // One set of active requests for the same venue whose times overlap
    public class BookingConflictGroup
    {
        public int VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public int VenueCapacity { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public List<BookingConflictEntry> Entries { get; set; } = new();
    }

    public class BookingConflictEntry
    {
        public Booking Booking { get; set; } = null!;

        // Most progressed stage, then earliest submitted. A hint for FAMO, not a decision
        public bool IsFirstInLine { get; set; }
    }
}
