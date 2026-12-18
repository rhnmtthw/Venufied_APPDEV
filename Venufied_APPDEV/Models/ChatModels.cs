
namespace Venufied_APPDEV.Models
{
    public class ChatAskResult
    {
        public string Reply { get; set; } = string.Empty;

        public ChatBookingDraft? Draft { get; set; }
    }

    public class ChatBookingDraft
    {
        public int VenueId { get; set; }
        public string VenueName { get; set; } = string.Empty;
        public DateTime StartDateTime { get; set; }
        public DateTime EndDateTime { get; set; }
        public int ExpectedAttendees { get; set; }
        public NatureOfActivity NatureOfActivity { get; set; }
        public string EventTitle { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
        public string RequestingPartyOrOrg { get; set; } = string.Empty;
        public string PersonInCharge { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string ContactNumber { get; set; } = string.Empty;
        public string? EndorserOrAdviserName { get; set; }
        public string? SecondaryEndorserName { get; set; }
        public string? ApproverName { get; set; }

        public decimal EstimatedFee { get; set; }

        public Booking ToBooking(int userId)
        {
            return new Booking
            {
                UserAccountId = userId,
                VenueId = VenueId,
                StartDateTime = StartDateTime,
                EndDateTime = EndDateTime,
                ExpectedAttendees = ExpectedAttendees,
                NatureOfActivity = NatureOfActivity,
                EventTitle = EventTitle?.Trim() ?? string.Empty,
                Purpose = Purpose?.Trim() ?? string.Empty,
                RequestingPartyOrOrg = RequestingPartyOrOrg?.Trim() ?? string.Empty,
                PersonInCharge = PersonInCharge?.Trim() ?? string.Empty,
                Position = Position?.Trim() ?? string.Empty,
                ContactNumber = ContactNumber?.Trim() ?? string.Empty,
                EndorserOrAdviserName = string.IsNullOrWhiteSpace(EndorserOrAdviserName) ? null : EndorserOrAdviserName.Trim(),
                SecondaryEndorserName = string.IsNullOrWhiteSpace(SecondaryEndorserName) ? null : SecondaryEndorserName.Trim(),
                ApproverName = string.IsNullOrWhiteSpace(ApproverName) ? null : ApproverName.Trim(),
                Status = BookingStatus.Pending
            };
        }
    }

    public class BookingConfirmResult
    {
        public bool Success { get; set; }
        public int? BookingId { get; set; }
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
    }
}
