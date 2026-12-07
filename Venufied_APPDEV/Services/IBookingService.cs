using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    public interface IBookingService
    {
        (bool IsValid, decimal EstimatedFee, string? ErrorMessage) CalculateEstimatedVenueFee(
            Venue venue, DateTime start, DateTime end);

        Task<(bool HasScheduleConflict, bool HasCapacityWarning, List<string> WarningMessages)> EvaluateBookingWarningsAsync(
            Venue venue, DateTime start, DateTime end, int expectedAttendees, int? ignoreBookingId = null);
    }
}