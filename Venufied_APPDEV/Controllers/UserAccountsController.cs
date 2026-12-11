using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Models;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Services;
using System.Security.Cryptography;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace Venufied_APPDEV.Controllers
{
    public class UserAccountsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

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
                ModelState.AddModelError("PasswordHash", "Password must be at least 6 characters long");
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

            account.IdNumber = normalizedId;
            account.Email = normalizedEmail;
            account.FullName = account.FullName.Trim();
            account.PasswordHash = HashPassword(password);
            account.IsEmailVerified = false;
            account.EmailOtpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            account.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(15);
            account.CreatedAtUtc = DateTime.UtcNow;

            _context.UserAccounts.Add(account);
            await _context.SaveChangesAsync();

            await _emailService.SendOtpEmailAsync(account.Email, account.FullName, account.EmailOtpCode!);

            TempData["InfoMessage"] = $"Account created! Please verify the 6-digit OTP code sent to {account.Email}.";
            return RedirectToAction(nameof(VerifyOtp), new { id = account.Id });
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

        // VERIFY OTP (Show Form): GET /UserAccounts/VerifyOtp/5
        [HttpGet]
        public async Task<IActionResult> VerifyOtp(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var account = await _context.UserAccounts.FindAsync(id);
            if (account == null)
            {
                return NotFound();
            }

            return View(account);
        }

        // VERIFY OTP (Check 6-Digit Code): POST /UserAccounts/VerifyOtp/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyOtp(int id, string? otpCode)
        {
            var account = await _context.UserAccounts.FindAsync(id);
            if (account == null)
            {
                return NotFound();
            }

            if (account.IsEmailVerified)
            {
                TempData["SuccessMessage"] = "Your email is already verified. You can log in now.";
                return RedirectToAction(nameof(Login));
            }

            string cleanCode = (otpCode ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(account.EmailOtpCode) || account.OtpExpiresAtUtc == null)
            {
                ModelState.AddModelError(nameof(account.EmailOtpCode), "No active OTP code was found. Please request a new code.");
                return View(account);
            }

            if (DateTime.UtcNow > account.OtpExpiresAtUtc.Value)
            {
                ModelState.AddModelError(nameof(account.EmailOtpCode), "This OTP code has expired. Please click Resend OTP.");
                return View(account);
            }

            if (!string.Equals(account.EmailOtpCode, cleanCode, StringComparison.Ordinal))
            {
                ModelState.AddModelError(nameof(account.EmailOtpCode), "Invalid 6-digit OTP code. Please try again.");
                return View(account);
            }

            account.IsEmailVerified = true;
            account.EmailOtpCode = null;
            account.OtpExpiresAtUtc = null;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Email verified successfully! You can now log in.";
            return RedirectToAction(nameof(Login));
        }

        // RESEND OTP: POST /UserAccounts/ResendOtp/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendOtp(int id)
        {
            var account = await _context.UserAccounts.FindAsync(id);
            if (account == null)
            {
                return NotFound();
            }

            account.EmailOtpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            account.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(15);

            await _context.SaveChangesAsync();

            account.EmailOtpCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            account.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(15);

            await _context.SaveChangesAsync();

            await _emailService.SendOtpEmailAsync(account.Email, account.FullName, account.EmailOtpCode!);

            TempData["InfoMessage"] = $"A new 6-digit OTP code was generated for {account.Email}.";
            return RedirectToAction(nameof(VerifyOtp), new { id = account.Id });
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
    }
}