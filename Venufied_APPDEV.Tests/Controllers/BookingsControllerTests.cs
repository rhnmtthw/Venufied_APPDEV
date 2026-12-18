using System.Security.Claims;
using Moq;

using Microsoft.EntityFrameworkCore;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

using Venufied_APPDEV.Controllers;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Venufied_APPDEV.Services;

namespace Venufied_APPDEV.Tests.Controllers
{
    [TestFixture]
    public class BookingsControllerTests
    {
        private ApplicationDbContext _context = null!;

        // Real BookingService so the tests check the actual business rules (e.g. the 48-hour cancel rule)
        private IBookingService _bookingService = null!;
        private Mock<IWebHostEnvironment> _env = null!;
        private Mock<IEmailService> _emailService = null!;
        private Mock<IFamoPdfService> _famoPdfService = null!;
        private Mock<IDashboardService> _dashboardService = null!;

        // =========================================
        // SETUP: CREATE IN-MEMORY DATABASE
        // =========================================

        [SetUp]
        public async Task Setup()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);

            await _context.Database.EnsureCreatedAsync();

            _bookingService = new BookingService(_context);

            // The controller loads bookings with their Venue and UserAccount,
            // so the related rows must exist or the bookings are filtered out
            _context.Venues.Add(new Venue
            {
                Id = 1,
                Name = "Test Hall",
                Category = "Hall",
                Location = "Main Building",
                Capacity = 300
            });

            for (int id = 1; id <= 3; id++)
            {
                _context.UserAccounts.Add(new UserAccount
                {
                    Id = id,
                    IdNumber = $"2026-00{id}",
                    FullName = $"Test User {id}",
                    Birthdate = new DateOnly(2000, 1, 1),
                    Email = $"user{id}@test.local",
                    PasswordHash = "hash",
                    Role = UserRole.Student
                });
            }

            await _context.SaveChangesAsync();
            _env = new Mock<IWebHostEnvironment>();
            _emailService = new Mock<IEmailService>();
            _famoPdfService = new Mock<IFamoPdfService>();
            _dashboardService = new Mock<IDashboardService>();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _context.DisposeAsync();
        }

        // =========================================
        // HELPER: CREATE CONTROLLER
        // =========================================

        private BookingsController CreateController(
            string? userId = "1",
            bool isAdmin = false)
        {
            var controller = new BookingsController(
                _context,
                _bookingService,
                _env.Object,
                _emailService.Object,
                _famoPdfService.Object,
                _dashboardService.Object
            );

            var claims = new List<Claim>();

            if (userId != null)
            {
                claims.Add(new Claim(
                    ClaimTypes.NameIdentifier,
                    userId
                ));
            }

            if (isAdmin)
            {
                claims.Add(new Claim(
                    ClaimTypes.Role,
                    "Admin"
                ));
            }

            var identity = new ClaimsIdentity(
                claims,
                "TestAuthentication"
            );

            var principal = new ClaimsPrincipal(identity);

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = principal
                }
            };

            controller.TempData = new TempDataDictionary(
                controller.HttpContext,
                Mock.Of<ITempDataProvider>()
            );

            return controller;
        }

        // =========================================
        // HELPER: CREATE TEST BOOKING
        // =========================================

        private Booking CreateBooking(
            int userId,
            string eventTitle = "Programming Seminar")
        {
            return new Booking
            {
                UserAccountId = userId,
                VenueId = 1,

                RequestingPartyOrOrg = "Computer Science Organization",
                PersonInCharge = "Juan Dela Cruz",
                Position = "President",
                ContactNumber = "09123456789",

                NatureOfActivity = NatureOfActivity.AcademicRequirement,

                EventTitle = eventTitle,
                Purpose = "Educational seminar",

                StartDateTime = DateTime.Now.AddDays(10),
                EndDateTime = DateTime.Now.AddDays(10).AddHours(3),

                ExpectedAttendees = 100,

                EstimatedVenueRentalFee = 5000m,
                FinalTotalFee = 5000m,

                Status = BookingStatus.Pending
            };
        }

        // =========================================
        // TEST 1: USER VIEWS OWN BOOKINGS
        // BC001
        // =========================================

        [Test]
        public async Task Index_UserViewsBookings_ReturnsOnlyOwnBookings()
        {
            // ARRANGE
            _context.Bookings.AddRange(
                CreateBooking(1, "User 1 Seminar"),
                CreateBooking(2, "User 2 Seminar")
            );

            await _context.SaveChangesAsync();

            var controller = CreateController(userId: "1");

            // ACT
            var result = await controller.Index(null, null, null, null);

            // ASSERT
            var viewResult = result as ViewResult;

            Assert.That(viewResult, Is.Not.Null);

            var bookings = viewResult!.Model as List<Booking>;

            Assert.That(bookings, Is.Not.Null);
            Assert.That(bookings!.Count, Is.EqualTo(1));

            Assert.That(
                bookings.All(b => b.UserAccountId == 1),
                Is.True
            );
        }

        // =========================================
        // TEST 2: ADMIN VIEWS ALL BOOKINGS
        // BC002
        // =========================================

        [Test]
        public async Task Index_AdminViewsBookings_ReturnsAllBookings()
        {
            // ARRANGE
            _context.Bookings.AddRange(
                CreateBooking(1),
                CreateBooking(2),
                CreateBooking(3)
            );

            await _context.SaveChangesAsync();

            var controller = CreateController(
                userId: "99",
                isAdmin: true
            );

            // ACT
            var result = await controller.Index(null, null, null, null);

            // ASSERT
            var viewResult = result as ViewResult;

            Assert.That(viewResult, Is.Not.Null);

            var bookings = viewResult!.Model as List<Booking>;

            Assert.That(bookings, Is.Not.Null);
            Assert.That(bookings!.Count, Is.EqualTo(3));

            Assert.That(
                controller.ViewBag.PendingCount,
                Is.EqualTo(3)
            );
        }

        // =========================================
        // TEST 3: USER CANNOT VIEW OTHER USER'S BOOKING
        // BC003
        // =========================================

        [Test]
        public async Task Details_OtherUsersBooking_ReturnsForbid()
        {
            // ARRANGE
            var booking = CreateBooking(2);

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var controller = CreateController(userId: "1");

            // ACT
            var result = await controller.Details(booking.Id);

            // ASSERT
            Assert.That(
                result,
                Is.InstanceOf<ForbidResult>()
            );
        }

        // =========================================
        // TEST 4: USER VIEWS OWN BOOKING DETAILS
        // BC004
        // =========================================

        [Test]
        public async Task Details_OwnBooking_ReturnsViewResult()
        {
            // ARRANGE
            var booking = CreateBooking(1);

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var controller = CreateController(userId: "1");

            // ACT
            var result = await controller.Details(booking.Id);

            // ASSERT
            var viewResult = result as ViewResult;

            Assert.That(viewResult, Is.Not.Null);

            var returnedBooking = viewResult!.Model as Booking;

            Assert.That(returnedBooking, Is.Not.Null);
            Assert.That(returnedBooking!.Id, Is.EqualTo(booking.Id));
            Assert.That(returnedBooking.UserAccountId, Is.EqualTo(1));
        }

        // =========================================
        // TEST 5: BOOKING DOES NOT EXIST
        // BC005
        // =========================================

        [Test]
        public async Task Details_NonexistentBooking_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController(userId: "1");

            // ACT
            var result = await controller.Details(999);

            // ASSERT
            Assert.That(
                result,
                Is.InstanceOf<NotFoundResult>()
            );
        }

        // =========================================
        // TEST 6: NULL BOOKING ID
        // BC006
        // =========================================

        [Test]
        public async Task Details_NullId_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController(userId: "1");

            // ACT
            var result = await controller.Details(null);

            // ASSERT
            Assert.That(
                result,
                Is.InstanceOf<NotFoundResult>()
            );
        }

        // =========================================
        // TEST 7: DISPLAY CREATE FORM
        // BC007
        // =========================================

        [Test]
        public async Task Create_Get_ReturnsViewResult()
        {
            // ARRANGE
            var controller = CreateController(userId: "1");

            // ACT
            var result = await controller.Create();

            // ASSERT
            Assert.That(
                result,
                Is.InstanceOf<ViewResult>()
            );

            Assert.That(
                controller.ViewBag.VenueId,
                Is.Not.Null
            );
        }

        // =========================================
        // TEST 8: SUCCESSFUL BOOKING CANCELLATION
        // BC008
        // =========================================

        [Test]
        public async Task Cancel_ValidBooking_ChangesStatusToCancelled()
        {
            // ARRANGE
            var booking = CreateBooking(1);

            booking.StartDateTime = DateTime.Now.AddDays(10);

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var controller = CreateController(userId: "1");

            // ACT
            var result = await controller.Cancel(booking.Id);

            // ASSERT
            var savedBooking = await _context.Bookings.FindAsync(
                booking.Id
            );

            Assert.That(
                result,
                Is.InstanceOf<RedirectToActionResult>()
            );

            Assert.That(
                savedBooking!.Status,
                Is.EqualTo(BookingStatus.Cancelled)
            );

            Assert.That(
                savedBooking.UpdatedAtUtc,
                Is.Not.Null
            );
        }

        // =========================================
        // TEST 9: CANNOT CANCEL WITHIN 48 HOURS
        // BC009
        // =========================================

        [Test]
        public async Task Cancel_Within48Hours_DoesNotCancelBooking()
        {
            // ARRANGE
            var booking = CreateBooking(1);

            booking.StartDateTime = DateTime.Now.AddHours(24);

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var controller = CreateController(userId: "1");

            // ACT
            var result = await controller.Cancel(booking.Id);

            // ASSERT
            var savedBooking = await _context.Bookings.FindAsync(
                booking.Id
            );

            Assert.That(
                result,
                Is.InstanceOf<RedirectToActionResult>()
            );

            Assert.That(
                savedBooking!.Status,
                Is.EqualTo(BookingStatus.Pending)
            );

            Assert.That(
                controller.TempData["ErrorMessage"],
                Is.Not.Null
            );
        }

        // =========================================
        // TEST 10: USER CANNOT CANCEL ANOTHER USER'S BOOKING
        // BC010
        // =========================================

        [Test]
        public async Task Cancel_OtherUsersBooking_ReturnsForbid()
        {
            // ARRANGE
            var booking = CreateBooking(2);

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var controller = CreateController(userId: "1");

            // ACT
            var result = await controller.Cancel(booking.Id);

            // ASSERT
            Assert.That(
                result,
                Is.InstanceOf<ForbidResult>()
            );

            var savedBooking = await _context.Bookings.FindAsync(
                booking.Id
            );

            Assert.That(
                savedBooking!.Status,
                Is.EqualTo(BookingStatus.Pending)
            );
        }

        // =========================================
        // TEST 11: INVALID USER CLAIM
        // BC011
        // =========================================

        [Test]
        public async Task Index_InvalidUserClaim_ReturnsForbid()
        {
            // ARRANGE
            var controller = CreateController(userId: "invalid");

            // ACT
            var result = await controller.Index(null, null, null, null);

            // ASSERT
            Assert.That(
                result,
                Is.InstanceOf<ForbidResult>()
            );
        }

        // =========================================
        // TEST 12: ADMIN BOOKING STATISTICS
        // BC012
        // =========================================

        [Test]
        public async Task Index_Admin_ReturnsCorrectBookingStatistics()
        {
            // ARRANGE
            var pending = CreateBooking(1);
            pending.HasCapacityWarning = true;

            var approved = CreateBooking(2);
            approved.Status = BookingStatus.Confirmed;

            var rejected = CreateBooking(3);
            rejected.Status = BookingStatus.Rejected;

            _context.Bookings.AddRange(
                pending,
                approved,
                rejected
            );

            await _context.SaveChangesAsync();

            var controller = CreateController(
                userId: "99",
                isAdmin: true
            );

            // ACT
            await controller.Index(null, null, null, null);

            // ASSERT
            Assert.That(
                controller.ViewBag.PendingCount,
                Is.EqualTo(1)
            );

            Assert.That(
                controller.ViewBag.ApprovedCount,
                Is.EqualTo(1)
            );

            Assert.That(
                controller.ViewBag.FlaggedWarningsCount,
                Is.EqualTo(1)
            );
        }
    }
}
