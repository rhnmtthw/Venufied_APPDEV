using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Models;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Services;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text.Json;

namespace Venufied_APPDEV.Controllers
{
    public class UserAccountsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private const string PendingRegSessionKey = "PendingRegistration";

        public UserAccountsController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // Account Lookup: Get /UserAccounts?searchTerm=....
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index(string? searchTerm)
        {
            var query = _context.UserAccounts.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = searchTerm.Trim();
                query = query.Where(u =>
                    u.IdNumber.Contains(term) ||
                    u.Email.Contains(term) ||
                    u.FullName.Contains(term));
            }

            var accounts = await query
                .OrderBy(u => u.FullName)
                .ToListAsync();

            ViewData["SearchTerm"] = searchTerm;
            return View(accounts);
        }

        // READ SINGLE ACCOUNT: GET /UserAccounts/Details/5
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var account = await _context.UserAccounts
                .FirstOrDefaultAsync(u => u.Id == id);

            if (account == null)
            {
                return NotFound();
            }

            return View(account);
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // REGISTER (Save New Account): POST /UserAccounts/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            UserAccount account,
            string password,
            string? adminInviteToken,
            [FromServices] IConfiguration configuration)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                ModelState.AddModelError("password", "Password must be at least 6 characters long.");
            }

            if (account.Role == UserRole.Admin)
            {
                string? expectedToken = configuration["AdminInviteToken"];
                if (string.IsNullOrWhiteSpace(expectedToken) || adminInviteToken != expectedToken)
                {
                    ModelState.AddModelError(nameof(account.AdminInviteTokenUsed), "A valid FAMO Admin invite token is required to register as Admin.");
                }
                else
                {
                    account.AdminInviteTokenUsed = adminInviteToken.Trim();
                }
            }
            else
            {
                account.AdminInviteTokenUsed = null;
            }

            string normalizedEmail = account.Email.Trim().ToLowerInvariant();
            string normalizedId = account.IdNumber.Trim();

            bool emailExists = await _context.UserAccounts
                .AnyAsync(u => u.Email.ToLower() == normalizedEmail);
            if (emailExists)
            {
                ModelState.AddModelError(nameof(account.Email), "An account with this email already exists.");
            }

            bool idExists = await _context.UserAccounts
                .AnyAsync(u => u.IdNumber == normalizedId);
            if (idExists)
            {
                ModelState.AddModelError(nameof(account.IdNumber), "An account with this ID number already exists.");
            }

            ModelState.Remove(nameof(account.PasswordHash));

            if (!ModelState.IsValid)
            {
                return View(account);
            }

            var pending = new PendingRegistrationData
            {
                IdNumber = normalizedId,
                FullName = account.FullName.Trim(),
                Birthdate = account.Birthdate,
                Email = normalizedEmail,
                PasswordHash = HashPassword(password),
                Role = account.Role,
                OrgOrPosition = account.OrgOrPosition?.Trim(),
                DepartmentOrOffice = account.DepartmentOrOffice?.Trim(),
                AdminInviteTokenUsed = account.AdminInviteTokenUsed,
                EmailOtpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString(),
                OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(15)
            };

            HttpContext.Session.SetString(PendingRegSessionKey, JsonSerializer.Serialize(pending));

            await _emailService.SendOtpEmailAsync(pending.Email, pending.FullName, pending.EmailOtpCode);

            TempData["InfoMessage"] = $"We sent a 6-digit OTP code to {pending.Email}. Please verify it to complete registration.";
            return RedirectToAction(nameof(VerifyOtp));
        }

        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                100_000,
                HashAlgorithmName.SHA256,
                32);

            return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        }

        // VERIFY OTP (Show Form): GET /UserAccounts/VerifyOtp
        [HttpGet]
        public IActionResult VerifyOtp()
        {
            var pending = GetPendingRegistration();
            if (pending == null)
            {
                TempData["WarningMessage"] = "Your registration session expired. Please register again.";
                return RedirectToAction(nameof(Register));
            }

            var previewAccount = new UserAccount
            {
                Email = pending.Email,
                FullName = pending.FullName,
                EmailOtpCode = pending.EmailOtpCode
            };

            return View(previewAccount);
        }

        // VERIFY OTP (Check 6-Digit Code & Save to DB): POST /UserAccounts/VerifyOtp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyOtp(string? otpCode)
        {
            var pending = GetPendingRegistration();
            if (pending == null)
            {
                TempData["WarningMessage"] = "Your registration session expired. Please register again.";
                return RedirectToAction(nameof(Register));
            }

            var previewAccount = new UserAccount
            {
                Email = pending.Email,
                FullName = pending.FullName,
                EmailOtpCode = pending.EmailOtpCode
            };

            string cleanCode = (otpCode ?? string.Empty).Trim();

            if (DateTime.UtcNow > pending.OtpExpiresAtUtc)
            {
                ModelState.AddModelError(nameof(UserAccount.EmailOtpCode), "This OTP code has expired. Please click Resend OTP.");
                return View(previewAccount);
            }

            if (!string.Equals(pending.EmailOtpCode, cleanCode, StringComparison.Ordinal))
            {
                ModelState.AddModelError(nameof(UserAccount.EmailOtpCode), "Invalid 6-digit OTP code. Please try again.");
                return View(previewAccount);
            }

            // Re-check duplicates in case someone else registered while waiting for OTP
            bool duplicateExists = await _context.UserAccounts
                .AnyAsync(u => u.Email.ToLower() == pending.Email || u.IdNumber == pending.IdNumber);
            if (duplicateExists)
            {
                HttpContext.Session.Remove(PendingRegSessionKey);
                TempData["WarningMessage"] = "An account with this email or ID number was already registered.";
                return RedirectToAction(nameof(Register));
            }

            // OTP is confirmed -> now save the verified account to SQL Server
            var newAccount = new UserAccount
            {
                IdNumber = pending.IdNumber,
                FullName = pending.FullName,
                Birthdate = pending.Birthdate,
                Email = pending.Email,
                PasswordHash = pending.PasswordHash,
                Role = pending.Role,
                OrgOrPosition = pending.OrgOrPosition,
                DepartmentOrOffice = pending.DepartmentOrOffice,
                AdminInviteTokenUsed = pending.AdminInviteTokenUsed,
                IsEmailVerified = true,
                EmailOtpCode = null,
                OtpExpiresAtUtc = null,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.UserAccounts.Add(newAccount);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove(PendingRegSessionKey);

            TempData["SuccessMessage"] = "Email verified and account registered! You can now log in.";
            return RedirectToAction(nameof(Login));
        }

        // RESEND OTP: POST /UserAccounts/ResendOtp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendOtp()
        {
            var pending = GetPendingRegistration();
            if (pending == null)
            {
                TempData["WarningMessage"] = "Your registration session expired. Please register again.";
                return RedirectToAction(nameof(Register));
            }

            pending.EmailOtpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            pending.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(15);

            HttpContext.Session.SetString(PendingRegSessionKey, JsonSerializer.Serialize(pending));

            await _emailService.SendOtpEmailAsync(pending.Email, pending.FullName, pending.EmailOtpCode);

            TempData["InfoMessage"] = $"A new 6-digit OTP code was sent to {pending.Email}.";
            return RedirectToAction(nameof(VerifyOtp));
        }

        private PendingRegistrationData? GetPendingRegistration()
        {
            string? json = HttpContext.Session.GetString(PendingRegSessionKey);
            return string.IsNullOrEmpty(json)
                ? null
                : JsonSerializer.Deserialize<PendingRegistrationData>(json);
        }

        private class PendingRegistrationData
        {
            public string IdNumber { get; set; } = string.Empty;
            public string FullName { get; set; } = string.Empty;
            public DateOnly Birthdate { get; set; }
            public string Email { get; set; } = string.Empty;
            public string PasswordHash { get; set; } = string.Empty;
            public UserRole Role { get; set; }
            public string? OrgOrPosition { get; set; }
            public string? DepartmentOrOffice { get; set; }
            public string? AdminInviteTokenUsed { get; set; }
            public string EmailOtpCode { get; set; } = string.Empty;
            public DateTime OtpExpiresAtUtc { get; set; }
        }

        // LOGIN (Show Form): GET /UserAccounts/Login
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // LOGIN (Verify Credentials & Issue Cookie): POST /UserAccounts/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            string cleanEmail = (email ?? string.Empty).Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(cleanEmail) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(string.Empty, "Please enter both your email and password.");
                return View();
            }

            var account = await _context.UserAccounts
                .FirstOrDefaultAsync(u => u.Email == cleanEmail);

            if (account == null || !VerifyPassword(password, account.PasswordHash))
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View();
            }

            if (!account.IsEmailVerified)
            {
                TempData["WarningMessage"] = "Please verify your 6-digit email OTP code before logging in.";
                return RedirectToAction(nameof(VerifyOtp), new { id = account.Id });
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.FullName),
                new Claim(ClaimTypes.Email, account.Email),
                new Claim(ClaimTypes.Role, account.Role.ToString()),
                new Claim("IdNumber", account.IdNumber)
            };

            var claimsIdentity = new ClaimsIdentity(claims, "VenufiedCookie");
            var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

            await HttpContext.SignInAsync("VenufiedCookie", claimsPrincipal);

            TempData["SuccessMessage"] = $"Welcome back, {account.FullName}!";
            if (account.Role == UserRole.Admin)
            {
                return RedirectToAction("Index", "Bookings");
            }

            return RedirectToAction("Index", "Venues");
        }

        // LOGOUT: POST /UserAccounts/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("VenufiedCookie");
            return RedirectToAction(nameof(Login));
        }   

        // Helper: Checks a plain-text password against a stored "salt:hash" string
        private static bool VerifyPassword(string password, string storedHash)
        {
            string[] parts = storedHash.Split(':');
            if (parts.Length != 2)
            {
                return false;
            }

            byte[] salt = Convert.FromBase64String(parts[0]);
            byte[] expectedHash = Convert.FromBase64String(parts[1]);

            byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                100_000,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }

        // DELETE (Show Confirmation Page): GET /UserAccounts/Delete/5
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var account = await _context.UserAccounts
                .FirstOrDefaultAsync(u => u.Id == id);

            if (account == null)
            {
                return NotFound();
            }

            return View(account);
        }

        // DELETE (Actually Remove Account): POST /UserAccounts/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var account = await _context.UserAccounts.FindAsync(id);
            if (account == null)
            {
                return NotFound();
            }

            string? currentUserIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(currentUserIdClaim, out int currentUserId) && account.Id == currentUserId)
            {
                TempData["ErrorMessage"] = "You cannot delete your own currently logged-in Admin account.";
                return RedirectToAction(nameof(Index));
            }

            bool hasBookings = await _context.Bookings.AnyAsync(b => b.UserAccountId == id);
            if (hasBookings)
            {
                TempData["ErrorMessage"] = "This account cannot be deleted because it has existing venue bookings.";
                return RedirectToAction(nameof(Index));
            }

            _context.UserAccounts.Remove(account);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"User account for {account.FullName} ({account.IdNumber}) was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // FORCE DELETE (Show Confirmation + Booking Count): GET /UserAccounts/ForceDelete/5
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ForceDelete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var account = await _context.UserAccounts
                .Include(u => u.Bookings)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (account == null)
            {
                return NotFound();
            }

            return View(account);
        }

        // FORCE DELETE(Delete User + All Their Bookings): POST /UserAccounts/ForceDelete/5
        [HttpPost, ActionName("ForceDelete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ForceDeleteConfirmed(int id)
        {
            var account = await _context.UserAccounts
                .Include(u => u.Bookings)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (account == null)
            {
                return NotFound();
            }

            string? currentUserIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(currentUserIdClaim, out int currentUserId) && account.Id == currentUserId)
            {
                TempData["ErrorMessage"] = "You cannot delete your own currently logged-in Admin account.";
                return RedirectToAction(nameof(Index));
            }

            int deletedBookingsCount = account.Bookings.Count;

            if (account.Bookings.Any())
            {
                _context.Bookings.RemoveRange(account.Bookings);
            }

            _context.UserAccounts.Remove(account);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Deleted {account.FullName} ({account.IdNumber}) along with {deletedBookingsCount} booking(s).";
            return RedirectToAction(nameof(Index));
        }

        // FORGOT PASSWORD (Show Form): GET /UserAccounts/ForgotPassword
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // FORGOT PASSWORD (Generate & Email 6-Digit Reset OTP): POST /UserAccounts/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            string cleanEmail = (email ?? string.Empty).Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(cleanEmail))
            {
                ModelState.AddModelError(string.Empty, "Please enter your email address.");
                return View();
            }

            var account = await _context.UserAccounts
                .FirstOrDefaultAsync(u => u.Email.ToLower() == cleanEmail);

            if (account != null)
            {
                account.EmailOtpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
                account.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(15);

                await _context.SaveChangesAsync();

                await _emailService.SendPasswordResetOtpEmailAsync(
                    account.Email,
                    account.FullName,
                    account.EmailOtpCode);
            }

            TempData["InfoMessage"] = "If an account exists for that email, we sent a 6-digit password reset code. It expires in 15 minutes.";
            return RedirectToAction(nameof(ResetPassword), new { email = cleanEmail });
        }

        // RESET PASSWORD (Show Form): GET /UserAccounts/ResetPassword?email=...
        [HttpGet]
        public IActionResult ResetPassword(string? email)
        {
            ViewBag.Email = (email ?? string.Empty).Trim().ToLowerInvariant();
            return View();
        }

        // RESET PASSWORD (Verify OTP & Save New Password): POST /UserAccounts/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            string email,
            string otpCode,
            string newPassword,
            string confirmPassword)
        {
            string cleanEmail = (email ?? string.Empty).Trim().ToLowerInvariant();
            string cleanCode = (otpCode ?? string.Empty).Trim();
            ViewBag.Email = cleanEmail;

            if (string.IsNullOrWhiteSpace(cleanEmail))
            {
                ModelState.AddModelError(string.Empty, "Please enter your email address.");
                return View();
            }

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                ModelState.AddModelError(string.Empty, "New password must be at least 6 characters long.");
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError(string.Empty, "New password and confirmation password do not match.");
                return View();
            }

            var account = await _context.UserAccounts
                .FirstOrDefaultAsync(u => u.Email.ToLower() == cleanEmail);

            if (account == null ||
                string.IsNullOrWhiteSpace(account.EmailOtpCode) ||
                account.OtpExpiresAtUtc == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password reset code.");
                return View();
            }

            if (DateTime.UtcNow > account.OtpExpiresAtUtc.Value)
            {
                ModelState.AddModelError(string.Empty, "This reset code has expired. Please click Resend Code.");
                return View();
            }

            if (!string.Equals(account.EmailOtpCode, cleanCode, StringComparison.Ordinal))
            {
                ModelState.AddModelError(string.Empty, "Invalid 6-digit password reset code.");
                return View();
            }

            account.PasswordHash = HashPassword(newPassword);
            account.EmailOtpCode = null;
            account.OtpExpiresAtUtc = null;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Password reset successfully! You can now log in with your new password.";
            return RedirectToAction(nameof(Login));
        }

        // RESEND RESET OTP: POST /UserAccounts/ResendResetOtp
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendResetOtp(string email)
        {
            string cleanEmail = (email ?? string.Empty).Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(cleanEmail))
            {
                TempData["WarningMessage"] = "Please enter your email address first.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            var account = await _context.UserAccounts
                .FirstOrDefaultAsync(u => u.Email.ToLower() == cleanEmail);

            if (account != null)
            {
                account.EmailOtpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
                account.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(15);

                await _context.SaveChangesAsync();

                await _emailService.SendPasswordResetOtpEmailAsync(
                    account.Email,
                    account.FullName,
                    account.EmailOtpCode);
            }

            TempData["InfoMessage"] = "If an account exists for that email, a new 6-digit reset code was sent. It expires in 15 minutes.";
            return RedirectToAction(nameof(ResetPassword), new { email = cleanEmail });
        }
    }
}