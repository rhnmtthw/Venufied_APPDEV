namespace Venufied_APPDEV.Services
{
    public interface IEmailService
    {
        Task SendOtpEmailAsync(string toEmail, string fullName, string otpCode);
        Task SendPasswordResetOtpEmailAsync(string toEmail, string fullName, string otpCode);

        Task SendBookingStatusEmailAsync(
            string toEmail,
            string fullName,
            string eventTitle,
            string venueName,
            DateTime startDateTime,
            DateTime endDateTime,
            string status,
            decimal? finalTotalFee,
            string? famoRemarks,
            string? recommendationsSummary = null);

        Task SendVenueRateChangeEmailAsync(
            string toEmail,
            string fullName,
            string venueName,
            decimal dayInitialFee,
            decimal dayExtensionRate,
            decimal? nightInitialFee,
            decimal? nightExtensionRate);
    }
}