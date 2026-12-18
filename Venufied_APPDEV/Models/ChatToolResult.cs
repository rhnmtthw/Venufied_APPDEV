namespace Venufied_APPDEV.Models
{
    public class ChatToolResult
    {
        public object Payload { get; set; } = new { ok = false };

        public ChatBookingDraft? Draft { get; set; }
    }
}
