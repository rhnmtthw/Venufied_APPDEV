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

        public async Task SendBookingStatusEmailAsync(
            string toEmail,
            string fullName,
            string eventTitle,
            string venueName,
            DateTime startDateTime,
            DateTime endDateTime,
            string status,
            decimal? finalTotalFee,
            string? famoRemarks,
            string? recommendationsSummary = null)
        {
            // Green = good news, red = rejected, amber = still in progress
            string badgeColor = status switch
            {
                "Confirmed" or "Paid" => "#198754",
                "Rejected" => "#dc3545",
                _ => "#b45309"
            };

            string nextStep = status switch
            {
                "Returned" => "Please read the remarks below, then upload both signed PDFs again.",
                "Assessed" when finalTotalFee > 0 => "Please pay the amount below, then enter your Official Receipt number and date on the booking page.",
                "Assessed" => "No payment is needed. Please wait for FAMO's final confirmation.",
                "Paid" => "Your payment was verified. Please wait for FAMO's final confirmation.",
                "Confirmed" => "Your booking is final and the venue is reserved for you.",
                _ => string.Empty
            };

            string nextStepRow = nextStep.Length > 0 ? $"<p>{nextStep}</p>" : string.Empty;

            string schedule = $"{startDateTime:MMM dd, yyyy hh:mm tt} - {endDateTime:hh:mm tt}";

            string feeRow = finalTotalFee.HasValue
                ? $"<p><strong>Final Total Fee:</strong> &#8369;{finalTotalFee.Value:N2}</p>"
                : string.Empty;

            string remarksBlock = !string.IsNullOrWhiteSpace(famoRemarks)
                ? $"""
                  <div style="background: #f8f9fa; border-left: 4px solid #800000; padding: 10px 14px; margin: 14px 0;">
                      <strong>FAMO Remarks:</strong><br />
                      {WebUtility.HtmlEncode(famoRemarks)}
                  </div>
                  """
                : string.Empty;

            string recommendationsBlock = string.IsNullOrWhiteSpace(recommendationsSummary)
                ? string.Empty
                : $"""
                  <div style="background: #f8f9fa; border-left: 4px solid #0d6efd; padding: 10px 14px; margin: 14px 0;">
                      <strong>Suggested Alternatives:</strong><br />
                      {WebUtility.HtmlEncode(recommendationsSummary)}
                  </div>
                  """;

            string subject = $"Venufied Booking {status}: {eventTitle}";
            string body = $"""
                <div style="font-family: Arial, sans-serif; max-width: 520px; margin: auto; padding: 20px; border: 1px solid #ddd; border-radius: 8px;">
                    <h2 style="color: #800000; margin-top: 0;">Venufied Booking Update</h2>
                    <p>Hi <strong>{WebUtility.HtmlEncode(fullName)}</strong>,</p>
                    <p>Your venue reservation request has been updated by PUP FAMO:</p>
                    <p>
                        <strong>Status:</strong>
                        <span style="display: inline-block; padding: 3px 10px; border-radius: 4px; color: #fff; background: {badgeColor}; font-weight: bold;">
                            {WebUtility.HtmlEncode(status)}
                        </span>
                    </p>
                    <p><strong>Event:</strong> {WebUtility.HtmlEncode(eventTitle)}</p>
                    <p><strong>Venue:</strong> {WebUtility.HtmlEncode(venueName)}</p>
                    <p><strong>Schedule:</strong> {schedule}</p>
                    {nextStepRow}
                    {feeRow}
                    {remarksBlock}
                    {recommendationsBlock}
                    <p style="font-size: 12px; color: #666; margin-top: 20px;">
                        Log in to Venufied to view your full booking details.
                    </p>
                </div>
                """;

            await SendHtmlEmailAsync(toEmail, subject, body);
        }

        public async Task SendVenueRateChangeEmailAsync(
            string toEmail,
            string fullName,
            string venueName,
            decimal dayInitialFee,
            decimal dayExtensionRate,
            decimal? nightInitialFee,
            decimal? nightExtensionRate)
        {
            string nightRatesText = nightInitialFee.HasValue && nightExtensionRate.HasValue
                ? $"&#8369;{nightInitialFee.Value:N2} (initial 4 hrs) / &#8369;{nightExtensionRate.Value:N2} per extension hr"
                : "Not available for night rentals";

            string subject = $"Venufied Venue Rate Update: {venueName}";
            string body = $"""
                <div style="font-family: Arial, sans-serif; max-width: 520px; margin: auto; padding: 20px; border: 1px solid #ddd; border-radius: 8px;">
                    <h2 style="color: #800000; margin-top: 0;">PUP Venue Rate Update Notice</h2>
                    <p>Hi <strong>{WebUtility.HtmlEncode(fullName)}</strong>,</p>
                    <p>PUP FAMO has updated the rental rates for <strong>{WebUtility.HtmlEncode(venueName)}</strong>, which is linked to one or more of your upcoming reservations.</p>
                    <div style="background: #f8f9fa; padding: 12px 16px; border-radius: 6px; margin: 14px 0;">
                        <p style="margin: 4px 0;"><strong>Day Rate (8:00 AM - 5:00 PM):</strong> &#8369;{dayInitialFee:N2} (initial 4 hrs) / &#8369;{dayExtensionRate:N2} per extension hr</p>
                        <p style="margin: 4px 0;"><strong>Night Rate (8:00 PM - 12:00 MN):</strong> {nightRatesText}</p>
                    </div>
                    <p style="font-size: 12px; color: #666; margin-top: 20px;">
                        Please check your bookings in Venufied or coordinate with FAMO if you have questions about your upcoming schedule.
                    </p>
                </div>
                """;

            await SendHtmlEmailAsync(toEmail, subject, body);
        }
    }
}