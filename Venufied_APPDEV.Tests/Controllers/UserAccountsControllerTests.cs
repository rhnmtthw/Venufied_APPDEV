
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Venufied_APPDEV.Controllers;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Venufied_APPDEV.Services;
using Xunit;
using Assert = Xunit.Assert;

namespace Venufied_APPDEV.Tests.Controllers
{
    public class UserAccountsControllerTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly FakeEmailService _emailService;
        private readonly FakeAuthenticationService _authenticationService;
        private readonly TestSession _session;
        private readonly UserAccountsController _controller;

        public UserAccountsControllerTests()
        {
            // ARRANGE: Create a separate InMemory database for each test.
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);

            _emailService = new FakeEmailService();
            _authenticationService = new FakeAuthenticationService();
            _session = new TestSession();

            var services = new ServiceCollection();
            services.AddSingleton<IAuthenticationService>(
                _authenticationService);

            // RedirectToAction needs an IUrlHelperFactory in the request services.
            var urlHelperFactory = new Moq.Mock<IUrlHelperFactory>();
            urlHelperFactory
                .Setup(f => f.GetUrlHelper(Moq.It.IsAny<ActionContext>()))
                .Returns(new Moq.Mock<IUrlHelper>().Object);
            services.AddSingleton(urlHelperFactory.Object);

            var serviceProvider = services.BuildServiceProvider();

            var httpContext = new DefaultHttpContext
            {
                RequestServices = serviceProvider,
                Session = _session,
                User = new ClaimsPrincipal(
                    new ClaimsIdentity())
            };

            _controller = new UserAccountsController(
                _context,
                _emailService);

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };

            _controller.TempData = new TempDataDictionary(
                httpContext,
                new FakeTempDataProvider());
        }

        // --------------------------------------------------
        // TEST DATA HELPERS
        // --------------------------------------------------

        private async Task<UserAccount> AddAccount(
            string email = "student@example.com",
            string idNumber = "2026-0001",
            string fullName = "Juan Dela Cruz",
            UserRole role = UserRole.Student,
            bool verified = true,
            string? password = "password123")
        {
            var account = new UserAccount
            {
                IdNumber = idNumber,
                FullName = fullName,
                Birthdate = new DateOnly(2003, 5, 15),
                Email = email,
                PasswordHash = password == null
                    ? "invalid"
                    : CreatePasswordHash(password),
                Role = role,
                IsEmailVerified = verified
            };

            _context.UserAccounts.Add(account);
            await _context.SaveChangesAsync();

            return account;
        }

        private async Task<Booking> AddBooking(int userAccountId)
        {
            var booking = new Booking
            {
                UserAccountId = userAccountId,
                VenueId = 1,
                RequestingPartyOrOrg = "Computer Science Organization",
                PersonInCharge = "Juan Dela Cruz",
                Position = "President",
                ContactNumber = "09123456789",
                NatureOfActivity = NatureOfActivity.AcademicRequirement,
                EventTitle = "Seminar",
                Purpose = "Academic activity",
                StartDateTime = DateTime.UtcNow.AddDays(1),
                EndDateTime = DateTime.UtcNow.AddDays(1).AddHours(2),
                ExpectedAttendees = 50,
                Status = BookingStatus.Pending
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            return booking;
        }

        private static string CreatePasswordHash(string password)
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

        private UserAccount CreateValidRegistrationAccount()
        {
            return new UserAccount
            {
                IdNumber = "2026-0002",
                FullName = "Maria Santos",
                Birthdate = new DateOnly(2004, 3, 20),
                Email = "maria@example.com",
                PasswordHash = string.Empty,
                Role = UserRole.Student,
                OrgOrPosition = "Student",
                DepartmentOrOffice = "College of Computer Studies"
            };
        }

        private IConfiguration CreateConfiguration(
            string? adminToken = "admin-secret")
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["AdminInviteToken"] = adminToken
                    })
                .Build();
        }

        private void SetCurrentUser(int accountId)
        {
            var identity = new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        accountId.ToString())
                },
                "TestAuthentication");

            _controller.HttpContext.User =
                new ClaimsPrincipal(identity);
        }

        private string GetRegistrationOtp()
        {
            string json = _session.GetString("PendingRegistration")!;

            using var document = JsonDocument.Parse(json);

            return document.RootElement
                .GetProperty("EmailOtpCode")
                .GetString()!;
        }

        private async Task<string> PreparePendingRegistration()
        {
            var account = CreateValidRegistrationAccount();

            await _controller.Register(
                account,
                "password123",
                null,
                CreateConfiguration());

            return GetRegistrationOtp();
        }

        // --------------------------------------------------
        // INDEX TESTS
        // --------------------------------------------------

        [Fact]
        public async Task Index_ReturnsAllAccounts_WhenSearchTermIsNull()
        {
            // ARRANGE
            await AddAccount("juan@example.com", "001", "Juan");
            await AddAccount("maria@example.com", "002", "Maria");

            // ACT
            var result = await _controller.Index(null);

            // ASSERT
            var viewResult = Assert.IsType<ViewResult>(result);
            var accounts =
                Assert.IsAssignableFrom<IEnumerable<UserAccount>>(
                    viewResult.Model);

            Assert.Equal(2, accounts.Count());
        }

        [Fact]
        public async Task Index_ReturnsMatchingAccounts_WhenSearchTermIsProvided()
        {
            // ARRANGE
            await AddAccount("juan@example.com", "001", "Juan Dela Cruz");
            await AddAccount("maria@example.com", "002", "Maria Santos");

            // ACT
            var result = await _controller.Index("juan");

            // ASSERT
            var viewResult = Assert.IsType<ViewResult>(result);
            var accounts =
                Assert.IsAssignableFrom<IEnumerable<UserAccount>>(
                    viewResult.Model);

            Assert.Single(accounts);
            Assert.Equal("Juan Dela Cruz", accounts.First().FullName);
        }

        // --------------------------------------------------
        // DETAILS TESTS
        // --------------------------------------------------

        [Fact]
        public async Task Details_ReturnsNotFound_WhenIdIsNull()
        {
            // ARRANGE
            int? id = null;

            // ACT
            var result = await _controller.Details(id);

            // ASSERT
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Details_ReturnsNotFound_WhenAccountDoesNotExist()
        {
            // ARRANGE
            int id = 999;

            // ACT
            var result = await _controller.Details(id);

            // ASSERT
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Details_ReturnsAccount_WhenAccountExists()
        {
            // ARRANGE
            var account = await AddAccount();

            // ACT
            var result = await _controller.Details(account.Id);

            // ASSERT
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<UserAccount>(viewResult.Model);

            Assert.Equal(account.Id, model.Id);
            Assert.Equal(account.Email, model.Email);
        }

        // --------------------------------------------------
        // REGISTRATION TESTS
        // --------------------------------------------------

        [Fact]
        public async Task Register_ReturnsView_WhenPasswordIsTooShort()
        {
            // ARRANGE
            var account = CreateValidRegistrationAccount();

            // ACT
            var result = await _controller.Register(
                account,
                "123",
                null,
                CreateConfiguration());

            // ASSERT
            Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
            Assert.Empty(_emailService.OtpEmails);
        }

        [Fact]
        public async Task Register_ReturnsView_WhenEmailAlreadyExists()
        {
            // ARRANGE
            await AddAccount(email: "maria@example.com");

            var account = CreateValidRegistrationAccount();

            // ACT
            var result = await _controller.Register(
                account,
                "password123",
                null,
                CreateConfiguration());

            // ASSERT
            Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
            Assert.Contains(
                "Email",
                _controller.ModelState.Keys);
        }

        [Fact]
        public async Task Register_ReturnsView_WhenAdminTokenIsInvalid()
        {
            // ARRANGE
            var account = CreateValidRegistrationAccount();
            account.Role = UserRole.Admin;

            // ACT
            var result = await _controller.Register(
                account,
                "password123",
                "wrong-token",
                CreateConfiguration());

            // ASSERT
            Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
            Assert.Empty(_emailService.OtpEmails);
        }

        [Fact]
        public async Task Register_RedirectsToVerifyOtp_WhenRegistrationIsValid()
        {
            // ARRANGE
            var account = CreateValidRegistrationAccount();

            // ACT
            var result = await _controller.Register(
                account,
                "password123",
                null,
                CreateConfiguration());

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("VerifyOtp", redirect.ActionName);

            Assert.Single(_emailService.OtpEmails);
            Assert.Equal(
                "maria@example.com",
                _emailService.OtpEmails[0].Email);

            Assert.NotNull(
                _session.GetString("PendingRegistration"));
        }

        [Fact]
        public async Task Register_NormalizesEmailAndIdNumber()
        {
            // ARRANGE
            var account = CreateValidRegistrationAccount();
            account.Email = " MARIA@EXAMPLE.COM ";
            account.IdNumber = " 2026-0002 ";

            // ACT
            await _controller.Register(
                account,
                "password123",
                null,
                CreateConfiguration());

            // ASSERT
            string json = _session.GetString("PendingRegistration")!;

            using var document = JsonDocument.Parse(json);

            Assert.Equal(
                "maria@example.com",
                document.RootElement.GetProperty("Email").GetString());

            Assert.Equal(
                "2026-0002",
                document.RootElement.GetProperty("IdNumber").GetString());
        }

        // --------------------------------------------------
        // OTP VERIFICATION TESTS
        // --------------------------------------------------

        [Fact]
        public async Task VerifyOtp_RedirectsToRegister_WhenSessionIsMissing()
        {
            // ARRANGE
            string? otp = null;

            // ACT
            var result = await _controller.VerifyOtp(otp);

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("Register", redirect.ActionName);
        }

        [Fact]
        public async Task VerifyOtp_ReturnsView_WhenOtpIsIncorrect()
        {
            // ARRANGE
            await PreparePendingRegistration();

            // ACT
            var result = await _controller.VerifyOtp("000000");

            // ASSERT
            Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
            Assert.Empty(await _context.UserAccounts.ToListAsync());
        }

        [Fact]
        public async Task VerifyOtp_SavesVerifiedAccount_WhenOtpIsCorrect()
        {
            // ARRANGE
            string otp = await PreparePendingRegistration();

            // ACT
            var result = await _controller.VerifyOtp(otp);

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("Login", redirect.ActionName);

            var account = await _context.UserAccounts
                .SingleAsync();

            Assert.Equal("maria@example.com", account.Email);
            Assert.True(account.IsEmailVerified);
            Assert.Null(account.EmailOtpCode);
            Assert.Null(account.OtpExpiresAtUtc);

            Assert.Null(
                _session.GetString("PendingRegistration"));
        }

        [Fact]
        public async Task ResendOtp_SendsNewOtp_WhenPendingRegistrationExists()
        {
            // ARRANGE
            await PreparePendingRegistration();

            string oldOtp = GetRegistrationOtp();

            // ACT
            var result = await _controller.ResendOtp();

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("VerifyOtp", redirect.ActionName);
            Assert.Equal(2, _emailService.OtpEmails.Count);

            string newOtp = GetRegistrationOtp();

            Assert.Equal(6, newOtp.Length);
            Assert.NotEqual(oldOtp, newOtp);
        }

        // --------------------------------------------------
        // LOGIN TESTS
        // --------------------------------------------------

        [Fact]
        public async Task Login_ReturnsView_WhenCredentialsAreEmpty()
        {
            // ARRANGE
            string email = "";
            string password = "";

            // ACT
            var result = await _controller.Login(email, password);

            // ASSERT
            Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
        }

        [Fact]
        public async Task Login_ReturnsView_WhenPasswordIsIncorrect()
        {
            // ARRANGE
            await AddAccount(password: "password123");

            // ACT
            var result = await _controller.Login(
                "student@example.com",
                "wrongpassword");

            // ASSERT
            Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
        }

        [Fact]
        public async Task Login_RedirectsToVerifyOtp_WhenEmailIsNotVerified()
        {
            // ARRANGE
            var account = await AddAccount(verified: false);

            // ACT
            var result = await _controller.Login(
                account.Email,
                "password123");

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("VerifyOtp", redirect.ActionName);
        }

        [Fact]
        public async Task Login_RedirectsToVenues_WhenStudentCredentialsAreValid()
        {
            // ARRANGE
            var account = await AddAccount(
                role: UserRole.Student,
                verified: true);

            // ACT
            var result = await _controller.Login(
                account.Email,
                "password123");

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("Index", redirect.ActionName);
            Assert.Equal("Venues", redirect.ControllerName);

            Assert.NotNull(_authenticationService.SignedInPrincipal);
            Assert.Contains(
                _authenticationService.SignedInPrincipal!.Claims,
                c => c.Type == ClaimTypes.Role &&
                     c.Value == "Student");
        }

        [Fact]
        public async Task Login_RedirectsToBookings_WhenAdminCredentialsAreValid()
        {
            // ARRANGE
            var account = await AddAccount(
                email: "admin@example.com",
                idNumber: "ADMIN-001",
                role: UserRole.Admin);

            // ACT
            var result = await _controller.Login(
                account.Email,
                "password123");

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("Index", redirect.ActionName);
            Assert.Equal("Bookings", redirect.ControllerName);
        }

        [Fact]
        public async Task Logout_RedirectsToLogin_AndSignsOut()
        {
            // ARRANGE
            SetCurrentUser(1);

            // ACT
            var result = await _controller.Logout();

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("Login", redirect.ActionName);
            Assert.True(_authenticationService.WasSignedOut);
        }

        // --------------------------------------------------
        // DELETE TESTS
        // --------------------------------------------------

        [Fact]
        public async Task Delete_ReturnsNotFound_WhenIdIsNull()
        {
            // ARRANGE
            int? id = null;

            // ACT
            var result = await _controller.Delete(id);

            // ASSERT
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task DeleteConfirmed_ReturnsNotFound_WhenAccountDoesNotExist()
        {
            // ARRANGE
            int id = 999;

            // ACT
            var result = await _controller.DeleteConfirmed(id);

            // ASSERT
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task DeleteConfirmed_PreventsDeletingOwnAccount()
        {
            // ARRANGE
            var account = await AddAccount(role: UserRole.Admin);
            SetCurrentUser(account.Id);

            // ACT
            var result = await _controller.DeleteConfirmed(account.Id);

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("Index", redirect.ActionName);
            Assert.NotNull(
                await _context.UserAccounts.FindAsync(account.Id));
        }

        [Fact]
        public async Task DeleteConfirmed_PreventsDeletingAccountWithBookings()
        {
            // ARRANGE
            var account = await AddAccount();
            await AddBooking(account.Id);

            // ACT
            var result = await _controller.DeleteConfirmed(account.Id);

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("Index", redirect.ActionName);
            Assert.NotNull(
                await _context.UserAccounts.FindAsync(account.Id));
        }

        [Fact]
        public async Task DeleteConfirmed_DeletesAccount_WhenNoBookingsExist()
        {
            // ARRANGE
            var account = await AddAccount();

            // ACT
            var result = await _controller.DeleteConfirmed(account.Id);

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("Index", redirect.ActionName);
            Assert.Null(
                await _context.UserAccounts.FindAsync(account.Id));
        }

        // --------------------------------------------------
        // FORCE DELETE TESTS
        // --------------------------------------------------

        [Fact]
        public async Task ForceDeleteConfirmed_DeletesAccountAndBookings()
        {
            // ARRANGE
            var account = await AddAccount();
            await AddBooking(account.Id);
            await AddBooking(account.Id);

            // ACT
            var result =
                await _controller.ForceDeleteConfirmed(account.Id);

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("Index", redirect.ActionName);

            Assert.Null(
                await _context.UserAccounts.FindAsync(account.Id));

            Assert.Empty(
                await _context.Bookings
                    .Where(b => b.UserAccountId == account.Id)
                    .ToListAsync());
        }

        [Fact]
        public async Task ForceDeleteConfirmed_PreventsDeletingOwnAccount()
        {
            // ARRANGE
            var account = await AddAccount(role: UserRole.Admin);
            SetCurrentUser(account.Id);

            // ACT
            var result =
                await _controller.ForceDeleteConfirmed(account.Id);

            // ASSERT
            Assert.IsType<RedirectToActionResult>(result);

            Assert.NotNull(
                await _context.UserAccounts.FindAsync(account.Id));
        }

        // --------------------------------------------------
        // FORGOT PASSWORD TESTS
        // --------------------------------------------------

        [Fact]
        public async Task ForgotPassword_ReturnsView_WhenEmailIsEmpty()
        {
            // ARRANGE
            string email = "";

            // ACT
            var result = await _controller.ForgotPassword(email);

            // ASSERT
            Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
        }

        [Fact]
        public async Task ForgotPassword_SendsOtp_WhenAccountExists()
        {
            // ARRANGE
            var account = await AddAccount();

            // ACT
            var result = await _controller.ForgotPassword(
                " STUDENT@EXAMPLE.COM ");

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("ResetPassword", redirect.ActionName);
            Assert.Single(_emailService.PasswordResetEmails);

            var updatedAccount =
                await _context.UserAccounts.FindAsync(account.Id);

            Assert.NotNull(updatedAccount!.EmailOtpCode);
            Assert.Equal(6, updatedAccount.EmailOtpCode.Length);
            Assert.NotNull(updatedAccount.OtpExpiresAtUtc);
        }

        [Fact]
        public async Task ForgotPassword_DoesNotSendEmail_WhenAccountDoesNotExist()
        {
            // ARRANGE
            string email = "unknown@example.com";

            // ACT
            var result = await _controller.ForgotPassword(email);

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("ResetPassword", redirect.ActionName);
            Assert.Empty(_emailService.PasswordResetEmails);
        }

        // --------------------------------------------------
        // RESET PASSWORD TESTS
        // --------------------------------------------------

        [Fact]
        public async Task ResetPassword_ReturnsView_WhenPasswordsDoNotMatch()
        {
            // ARRANGE
            await AddAccount();

            // ACT
            var result = await _controller.ResetPassword(
                "student@example.com",
                "123456",
                "newpassword",
                "differentpassword");

            // ASSERT
            Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
        }

        [Fact]
        public async Task ResetPassword_ReturnsView_WhenOtpIsIncorrect()
        {
            // ARRANGE
            var account = await AddAccount();

            account.EmailOtpCode = "123456";
            account.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(10);

            await _context.SaveChangesAsync();

            // ACT
            var result = await _controller.ResetPassword(
                account.Email,
                "000000",
                "newpassword",
                "newpassword");

            // ASSERT
            Assert.IsType<ViewResult>(result);
            Assert.False(_controller.ModelState.IsValid);
        }

        [Fact]
        public async Task ResetPassword_ChangesPassword_WhenOtpIsCorrect()
        {
            // ARRANGE
            var account = await AddAccount();

            string oldPasswordHash = account.PasswordHash;

            account.EmailOtpCode = "123456";
            account.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(10);

            await _context.SaveChangesAsync();

            // ACT
            var result = await _controller.ResetPassword(
                account.Email,
                "123456",
                "newpassword",
                "newpassword");

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("Login", redirect.ActionName);

            var updatedAccount =
                await _context.UserAccounts.FindAsync(account.Id);

            Assert.NotEqual(
                oldPasswordHash,
                updatedAccount!.PasswordHash);

            Assert.Null(updatedAccount.EmailOtpCode);
            Assert.Null(updatedAccount.OtpExpiresAtUtc);
        }

        // --------------------------------------------------
        // RESEND PASSWORD RESET OTP TESTS
        // --------------------------------------------------

        [Fact]
        public async Task ResendResetOtp_SendsNewCode_WhenAccountExists()
        {
            // ARRANGE
            var account = await AddAccount();

            // ACT
            var result = await _controller.ResendResetOtp(
                account.Email);

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("ResetPassword", redirect.ActionName);
            Assert.Single(_emailService.PasswordResetEmails);

            var updatedAccount =
                await _context.UserAccounts.FindAsync(account.Id);

            Assert.NotNull(updatedAccount!.EmailOtpCode);
            Assert.Equal(6, updatedAccount.EmailOtpCode.Length);
        }

        [Fact]
        public async Task ResendResetOtp_RedirectsToForgotPassword_WhenEmailIsEmpty()
        {
            // ARRANGE
            string email = "";

            // ACT
            var result = await _controller.ResendResetOtp(email);

            // ASSERT
            var redirect =
                Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal("ForgotPassword", redirect.ActionName);
        }

        // --------------------------------------------------
        // CLEANUP
        // --------------------------------------------------

        public void Dispose()
        {
            _context.Dispose();
        }
    }

    // ======================================================
    // FAKE EMAIL SERVICE
    // ======================================================

    public class FakeEmailService : IEmailService
    {
        public List<(string Email, string Name, string Otp)> OtpEmails
        { get; } = new();

        public List<(string Email, string Name, string Otp)> PasswordResetEmails
        { get; } = new();

        public Task SendOtpEmailAsync(
            string toEmail,
            string fullName,
            string otpCode)
        {
            OtpEmails.Add((toEmail, fullName, otpCode));
            return Task.CompletedTask;
        }

        public Task SendPasswordResetOtpEmailAsync(
            string toEmail,
            string fullName,
            string otpCode)
        {
            PasswordResetEmails.Add((toEmail, fullName, otpCode));
            return Task.CompletedTask;
        }

        public Task SendBookingStatusEmailAsync(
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
            return Task.CompletedTask;
        }

        public Task SendVenueRateChangeEmailAsync(
            string toEmail,
            string fullName,
            string venueName,
            decimal dayInitialFee,
            decimal dayExtensionRate,
            decimal? nightInitialFee,
            decimal? nightExtensionRate)
        {
            return Task.CompletedTask;
        }
    }

    // ======================================================
    // FAKE AUTHENTICATION SERVICE
    // ======================================================

    public class FakeAuthenticationService : IAuthenticationService
    {
        public ClaimsPrincipal? SignedInPrincipal { get; private set; }

        public bool WasSignedOut { get; private set; }

        public Task<AuthenticateResult> AuthenticateAsync(
            HttpContext context,
            string? scheme)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        public Task ChallengeAsync(
            HttpContext context,
            string? scheme,
            AuthenticationProperties? properties)
        {
            return Task.CompletedTask;
        }

        public Task ForbidAsync(
            HttpContext context,
            string? scheme,
            AuthenticationProperties? properties)
        {
            return Task.CompletedTask;
        }

        public Task SignInAsync(
            HttpContext context,
            string? scheme,
            ClaimsPrincipal principal,
            AuthenticationProperties? properties)
        {
            SignedInPrincipal = principal;
            return Task.CompletedTask;
        }

        public Task SignOutAsync(
            HttpContext context,
            string? scheme,
            AuthenticationProperties? properties)
        {
            WasSignedOut = true;
            return Task.CompletedTask;
        }
    }

    // ======================================================
    // FAKE TEMP DATA PROVIDER
    // ======================================================

    public class FakeTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(
            HttpContext context)
        {
            return new Dictionary<string, object>();
        }

        public void SaveTempData(
            HttpContext context,
            IDictionary<string, object> values)
        {
        }
    }

    // ======================================================
    // FAKE SESSION
    // ======================================================

    public class TestSession : ISession
    {
        private readonly Dictionary<string, byte[]> _storage = new();

        public bool IsAvailable => true;

        public string Id => "TestSessionId";

        public IEnumerable<string> Keys => _storage.Keys;

        public void Clear()
        {
            _storage.Clear();
        }

        public Task CommitAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task LoadAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public void Remove(string key)
        {
            _storage.Remove(key);
        }

        public void Set(string key, byte[] value)
        {
            _storage[key] = value;
        }

        public bool TryGetValue(string key, out byte[]? value)
        {
            if (_storage.TryGetValue(key, out var storedValue))
            {
                value = storedValue;
                return true;
            }

            value = null;
            return false;
        }

        public string? GetString(string key)
        {
            return TryGetValue(key, out var value)
                ? System.Text.Encoding.UTF8.GetString(value!)
                : null;
        }
    }
}
