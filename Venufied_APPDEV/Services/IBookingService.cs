using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    public interface IBookingService
    {
        (bool IsValid, decimal EstimatedFee, string? ErrorMessage) CalculateEstimatedVenueFee(
            Venue venue, DateTime start, DateTime end);

        Task<(bool HasScheduleConflict, bool HasCapacityWarning, List<string> WarningMessages)> EvaluateBookingWarningsAsync(
            Venue venue, DateTime start, DateTime end, int expectedAttendees, int? ignoreBookingId = null);

        Task<List<BookingWarningReason>> GetWarningReasonsAsync(Booking booking, bool revealOtherBookings);

        Task<List<FreeTimeSlot>> GetFreeSlotsAsync(int venueId, DateTime date);

        Task<List<AlternativeVenueRecommendation>> GetAlternativeVenuesAsync(
            DateTime start,
            DateTime end,
            int expectedAttendees,
            int? excludeVenueId = null);

        Task<BookingConflictCheckResult> CheckConflictAndRecommendationsAsync(
            int venueId,
            DateTime start,
            DateTime end,
            int expectedAttendees);

        DateTime GetCancellationDeadline(Booking booking);
        bool CanUserCancel(Booking booking, DateTime now);
        bool CanUserEdit(Booking booking);
        bool CanUserDelete(Booking booking);
        bool CanReturnForReupload(Booking booking);

        bool CanAssessFees(Booking booking);

        void ApplyFeeAssessment(
            Booking booking,
            decimal venueRentalFee,
            decimal energyFee,
            bool waiveVenueRental,
            bool waiveEnergyFee);

        bool CanSubmitPayment(Booking booking);

        bool CanVerifyPayment(Booking booking);

        bool CanConfirm(Booking booking);

        bool CanReject(Booking booking);

        Task<bool> HasConfirmedOverlapAsync(Booking booking);

        Task<List<Booking>> GetCompetingRequestsAsync(Booking booking);

        List<(string Field, string Message)> GetRequiredEndorserErrors(Booking booking);

        Task<BookingValidationResult> ValidateNewBookingAsync(Booking booking);
    }
}
