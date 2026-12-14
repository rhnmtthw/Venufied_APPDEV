using System.Net;
using System.Net.Mail;

namespace Venufied_APPDEV.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendOtpEmailAsync(string toEmail, string fullName, string otpCode)
        {
            string subject = "Venufied Email Verification Code (OTP)";
            string body = $"""
                <div style="font-family: Arial, sans-serif; max-width: 480px; margin: auto; padding: 20px; border: 1px solid #ddd; border-radius: 8px;">
                    <h2 style="color: #800000;">Venufied Account Verification</h2>
                    <p>Hi <strong>{WebUtility.HtmlEncode(fullName)}</strong>,</p>
                    <p>Use the 6-digit code below to verify your email address. This code expires in <strong>15 minutes</strong>.</p>
                    <div style="font-size: 28px; font-weight: bold; letter-spacing: 6px; text-align: center; padding: 14px; background: #f4f4f4; border-radius: 6px; margin: 16px 0;">
                        {otpCode}
                    </div>
                    <p style="font-size: 12px; color: #666;">If you did not request this account, you can safely ignore this email.</p>
                </div>
                """;

            await SendHtmlEmailAsync(toEmail, subject, body);
        }

        public async Task SendPasswordResetOtpEmailAsync(string toEmail, string fullName, string otpCode)
        {
            string subject = "Venufied Password Reset Code (OTP)";
            string body = $"""
                <div style="font-family: Arial, sans-serif; max-width: 480px; margin: auto; padding: 20px; border: 1px solid #ddd; border-radius: 8px;">
                    <h2 style="color: #800000;">Venufied Password Reset</h2>
                    <p>Hi <strong>{WebUtility.HtmlEncode(fullName)}</strong>,</p>
                    <p>We received a request to reset your password. Use the 6-digit code below to set a new password. This code expires in <strong>15 minutes</strong>.</p>
                    <div style="font-size: 28px; font-weight: bold; letter-spacing: 6px; text-align: center; padding: 14px; background: #f4f4f4; border-radius: 6px; margin: 16px 0;">
                        {otpCode}
                    </div>
                    <p style="font-size: 12px; color: #666;">If you did not request a password reset, you can safely ignore this email—your current password will stay the same.</p>
                </div>
                """;

            await SendHtmlEmailAsync(toEmail, subject, body);
        }

        private async Task SendHtmlEmailAsync(string toEmail, string subject, string htmlBody)
        {
            string senderName = _configuration["EmailSettings:SenderName"] ?? "Venufied - PUP FAMO";
            string? senderEmail = _configuration["EmailSettings:SenderEmail"];
            string? appPassword = _configuration["EmailSettings:AppPassword"];

            if (string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(appPassword))
            {
                return;
            }

            using var smtpClient = new SmtpClient("smtp.gmail.com", 587)
            {
                Credentials = new NetworkCredential(senderEmail, appPassword),
                EnableSsl = true
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };

            mailMessage.To.Add(toEmail);

            await smtpClient.SendMailAsync(mailMessage);
        }
    }
}