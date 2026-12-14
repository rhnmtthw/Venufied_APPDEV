namespace Venufied_APPDEV.Services
{
    public interface IEmailService
    {
        Task SendOtpEmailAsync(string toEmail, string fullName, string otpCode);
        Task SendPasswordResetOtpEmailAsync(string toEmail, string fullName, string otpCode);
    }
}