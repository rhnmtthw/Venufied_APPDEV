namespace Venufied_APPDEV.Models
{
    public enum BookingWarningKind
    {
        ScheduleConflict,
        Capacity
    }

    public class BookingWarningReason
    {
        public BookingWarningKind Kind { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}
