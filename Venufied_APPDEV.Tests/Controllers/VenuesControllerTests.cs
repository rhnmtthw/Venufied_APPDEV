
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using Venufied_APPDEV.Controllers;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Venufied_APPDEV.Services;

namespace Venufied_APPDEV.Tests.Controllers
{
    [TestFixture]
    public class VenuesControllerTests
    {
        private ApplicationDbContext _context = null!;
        private Mock<IEmailService> _emailService = null!;

        [SetUp]
        public async Task Setup()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);

            await _context.Database.EnsureCreatedAsync();

            _emailService = new Mock<IEmailService>();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _context.DisposeAsync();
        }

        // Creates the controller for testing.
        private VenuesController CreateController()
        {
            var controller = new VenuesController(
                _context,
                _emailService.Object
            );

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            controller.TempData = new TempDataDictionary(
                controller.HttpContext,
                Mock.Of<ITempDataProvider>()
            );

            return controller;
        }

        // Creates a valid venue for testing.
        private Venue CreateValidVenue(
            string name = "Computer Laboratory",
            string category = "Laboratory",
            string location = "Main Building")
        {
            return new Venue
            {
                Name = name,
                Category = category,
                Location = location,
                Capacity = 40,
                Amenity = "Computers and Projector",
                Guidelines = "Maintain cleanliness.",
                DayInitialFourHoursFee = 1000m,
                DayExtensionHourlyRate = 200m,
                NightInitialFourHoursFee = 1500m,
                NightExtensionHourlyRate = 300m,
                IsRentable = true
            };
        }

        // Adds a venue to the InMemory database.
        private async Task<Venue> AddVenueAsync(Venue venue)
        {
            _context.Venues.Add(venue);
            await _context.SaveChangesAsync();

            return venue;
        }

        // ------------------------------------------------
        // INDEX TESTS
        // ------------------------------------------------

        // VC001: Display all venues in alphabetical order.
        [Test]
        public async Task VC001_Index_ReturnsAllVenuesInAlphabeticalOrder()
        {
            // ARRANGE
            await AddVenueAsync(CreateValidVenue("Science Hall"));
            await AddVenueAsync(CreateValidVenue("Auditorium"));
            await AddVenueAsync(CreateValidVenue("Computer Laboratory"));

            var controller = CreateController();

            // ACT
            var result = await controller.Index(null, null, null);

            // ASSERT
            var viewResult = result as ViewResult;
            Assert.That(viewResult, Is.Not.Null);

            var venues = viewResult!.Model as List<Venue>;

            Assert.That(venues, Is.Not.Null);
            Assert.That(venues!.Count, Is.EqualTo(3));
            Assert.That(venues[0].Name, Is.EqualTo("Auditorium"));
            Assert.That(venues[1].Name, Is.EqualTo("Computer Laboratory"));
            Assert.That(venues[2].Name, Is.EqualTo("Science Hall"));
        }

        // VC002: Search venues by name.
        [Test]
        public async Task VC002_Index_SearchByName_ReturnsMatchingVenue()
        {
            // ARRANGE
            await AddVenueAsync(CreateValidVenue("Computer Laboratory"));
            await AddVenueAsync(CreateValidVenue("Main Auditorium"));

            var controller = CreateController();

            // ACT
            var result = await controller.Index("Computer", null, null);

            // ASSERT
            var viewResult = result as ViewResult;
            var venues = viewResult!.Model as List<Venue>;

            Assert.That(venues, Has.Count.EqualTo(1));
            Assert.That(venues![0].Name, Is.EqualTo("Computer Laboratory"));
        }

        // VC003: Search venues by location.
        [Test]
        public async Task VC003_Index_SearchByLocation_ReturnsMatchingVenue()
        {
            // ARRANGE
            await AddVenueAsync(
                CreateValidVenue("Laboratory", "Academic", "Building A")
            );

            await AddVenueAsync(
                CreateValidVenue("Auditorium", "Event Hall", "Building B")
            );

            var controller = CreateController();

            // ACT
            var result = await controller.Index("Building B", null, null);

            // ASSERT
            var viewResult = result as ViewResult;
            var venues = viewResult!.Model as List<Venue>;

            Assert.That(venues, Has.Count.EqualTo(1));
            Assert.That(venues![0].Name, Is.EqualTo("Auditorium"));
        }

        // VC004: Filter venues by category.
        [Test]
        public async Task VC004_Index_FilterByCategory_ReturnsMatchingVenues()
        {
            // ARRANGE
            await AddVenueAsync(
                CreateValidVenue("Venue A", "Laboratory")
            );

            await AddVenueAsync(
                CreateValidVenue("Venue B", "Auditorium")
            );

            await AddVenueAsync(
                CreateValidVenue("Venue C", "Laboratory")
            );

            var controller = CreateController();

            // ACT
            var result = await controller.Index(null, "Laboratory", null);

            // ASSERT
            var viewResult = result as ViewResult;
            var venues = viewResult!.Model as List<Venue>;

            Assert.That(venues, Has.Count.EqualTo(2));
            Assert.That(venues!.All(v => v.Category == "Laboratory"), Is.True);
        }

        // VC005: Show only rentable venues.
        [Test]
        public async Task VC005_Index_RentableOnly_ReturnsRentableVenues()
        {
            // ARRANGE
            var rentableVenue = CreateValidVenue("Venue A");
            rentableVenue.IsRentable = true;

            var unavailableVenue = CreateValidVenue("Venue B");
            unavailableVenue.IsRentable = false;

            await AddVenueAsync(rentableVenue);
            await AddVenueAsync(unavailableVenue);

            var controller = CreateController();

            // ACT
            var result = await controller.Index(null, null, true);

            // ASSERT
            var viewResult = result as ViewResult;
            var venues = viewResult!.Model as List<Venue>;

            Assert.That(venues, Has.Count.EqualTo(1));
            Assert.That(venues![0].Name, Is.EqualTo("Venue A"));
            Assert.That(venues[0].IsRentable, Is.True);
        }

        // VC006: Display category options.
        [Test]
        public async Task VC006_Index_LoadsDistinctCategories()
        {
            // ARRANGE
            await AddVenueAsync(CreateValidVenue("Venue A", "Laboratory"));
            await AddVenueAsync(CreateValidVenue("Venue B", "Laboratory"));
            await AddVenueAsync(CreateValidVenue("Venue C", "Auditorium"));

            var controller = CreateController();

            // ACT
            await controller.Index(null, null, null);

            // ASSERT
            var categories = controller.ViewBag.Categories as List<string>;

            Assert.That(categories, Is.Not.Null);
            Assert.That(categories, Has.Count.EqualTo(2));
            Assert.That(categories, Is.Ordered);
        }

        // ------------------------------------------------
        // CREATE TESTS
        // ------------------------------------------------

        // VC007: Display the Create form.
        [Test]
        public void VC007_Create_Get_ReturnsView()
        {
            // ARRANGE
            var controller = CreateController();

            // ACT
            var result = controller.Create();

            // ASSERT
            Assert.That(result, Is.InstanceOf<ViewResult>());
        }

        // VC008: Save a valid venue.
        [Test]
        public async Task VC008_Create_Post_ValidVenue_SavesVenue()
        {
            // ARRANGE
            var controller = CreateController();
            var venue = CreateValidVenue();

            // ACT
            var result = await controller.Create(venue);

            // ASSERT
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var savedVenue = await _context.Venues
                .FirstOrDefaultAsync(v => v.Name == "Computer Laboratory");

            Assert.That(savedVenue, Is.Not.Null);
            Assert.That(savedVenue!.Category, Is.EqualTo("Laboratory"));
            Assert.That(savedVenue.Capacity, Is.EqualTo(40));
            Assert.That(savedVenue.UpdatedAtUtc, Is.Not.EqualTo(default(DateTime)));
        }

        // VC009: Invalid model should not be saved.
        [Test]
        public async Task VC009_Create_Post_InvalidModel_ReturnsView()
        {
            // ARRANGE
            var controller = CreateController();
            var venue = CreateValidVenue();

            controller.ModelState.AddModelError(
                "Name",
                "Venue name is required."
            );

            // ACT
            var result = await controller.Create(venue);

            // ASSERT
            Assert.That(result, Is.InstanceOf<ViewResult>());
            Assert.That(await _context.Venues.CountAsync(), Is.EqualTo(0));
        }

        // ------------------------------------------------
        // DETAILS TESTS
        // ------------------------------------------------

        // VC010: Display an existing venue.
        [Test]
        public async Task VC010_Details_ExistingVenue_ReturnsVenue()
        {
            // ARRANGE
            var venue = await AddVenueAsync(CreateValidVenue());
            var controller = CreateController();

            // ACT
            var result = await controller.Details(venue.Id);

            // ASSERT
            var viewResult = result as ViewResult;
            Assert.That(viewResult, Is.Not.Null);

            var model = viewResult!.Model as Venue;

            Assert.That(model, Is.Not.Null);
            Assert.That(model!.Id, Is.EqualTo(venue.Id));
        }

        // VC011: Null ID should return NotFound.
        [Test]
        public async Task VC011_Details_NullId_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController();

            // ACT
            var result = await controller.Details(null);

            // ASSERT
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // VC012: Nonexistent venue should return NotFound.
        [Test]
        public async Task VC012_Details_NonexistentVenue_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController();

            // ACT
            var result = await controller.Details(999);

            // ASSERT
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // ------------------------------------------------
        // EDIT TESTS
        // ------------------------------------------------

        // VC013: Display the Edit form.
        [Test]
        public async Task VC013_Edit_Get_ExistingVenue_ReturnsView()
        {
            // ARRANGE
            var venue = await AddVenueAsync(CreateValidVenue());
            var controller = CreateController();

            // ACT
            var result = await controller.Edit(venue.Id);

            // ASSERT
            var viewResult = result as ViewResult;

            Assert.That(viewResult, Is.Not.Null);
            Assert.That(viewResult!.Model, Is.InstanceOf<Venue>());
        }

        // VC014: Edit with null ID.
        [Test]
        public async Task VC014_Edit_Get_NullId_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController();

            // ACT
            var result = await controller.Edit(null);

            // ASSERT
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // VC015: Edit a nonexistent venue.
        [Test]
        public async Task VC015_Edit_Get_NonexistentVenue_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController();

            // ACT
            var result = await controller.Edit(999);

            // ASSERT
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // VC016: ID mismatch should return NotFound.
        [Test]
        public async Task VC016_Edit_Post_IdMismatch_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController();
            var venue = CreateValidVenue();
            venue.Id = 2;

            // ACT
            var result = await controller.Edit(1, venue);

            // ASSERT
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // VC017: Invalid model should not update the venue.
        [Test]
        public async Task VC017_Edit_Post_InvalidModel_ReturnsView()
        {
            // ARRANGE
            var existingVenue = await AddVenueAsync(
                CreateValidVenue("Old Venue")
            );

            var updatedVenue = CreateValidVenue("New Venue");
            updatedVenue.Id = existingVenue.Id;

            var controller = CreateController();

            controller.ModelState.AddModelError(
                "Name",
                "Invalid venue name."
            );

            // ACT
            var result = await controller.Edit(
                existingVenue.Id,
                updatedVenue
            );

            // ASSERT
            Assert.That(result, Is.InstanceOf<ViewResult>());

            var savedVenue = await _context.Venues.FindAsync(existingVenue.Id);

            Assert.That(savedVenue!.Name, Is.EqualTo("Old Venue"));
        }

        // VC018: Save updated venue information.
        [Test]
        public async Task VC018_Edit_Post_ValidVenue_UpdatesVenue()
        {
            // ARRANGE
            var existingVenue = await AddVenueAsync(
                CreateValidVenue("Old Venue")
            );

            var updatedVenue = CreateValidVenue("Updated Venue");
            updatedVenue.Id = existingVenue.Id;
            updatedVenue.Capacity = 100;
            updatedVenue.Location = "New Building";

            var controller = CreateController();

            // ACT
            var result = await controller.Edit(
                existingVenue.Id,
                updatedVenue
            );

            // ASSERT
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var savedVenue = await _context.Venues.FindAsync(existingVenue.Id);

            Assert.That(savedVenue!.Name, Is.EqualTo("Updated Venue"));
            Assert.That(savedVenue.Capacity, Is.EqualTo(100));
            Assert.That(savedVenue.Location, Is.EqualTo("New Building"));
        }

        // VC019: Editing a missing venue should return NotFound.
        [Test]
        public async Task VC019_Edit_Post_NonexistentVenue_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController();
            var venue = CreateValidVenue();
            venue.Id = 999;

            // ACT
            var result = await controller.Edit(999, venue);

            // ASSERT
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // ------------------------------------------------
        // TOGGLE RENTABLE TESTS
        // ------------------------------------------------

        // VC020: Disable a rentable venue.
        [Test]
        public async Task VC020_ToggleRentable_RentableVenue_DisablesVenue()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.IsRentable = true;

            await AddVenueAsync(venue);

            var controller = CreateController();

            // ACT
            var result = await controller.ToggleRentable(venue.Id);

            // ASSERT
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var updatedVenue = await _context.Venues.FindAsync(venue.Id);

            Assert.That(updatedVenue!.IsRentable, Is.False);
        }

        // VC021: Enable a disabled venue.
        [Test]
        public async Task VC021_ToggleRentable_DisabledVenue_EnablesVenue()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.IsRentable = false;

            await AddVenueAsync(venue);

            var controller = CreateController();

            // ACT
            var result = await controller.ToggleRentable(venue.Id);

            // ASSERT
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var updatedVenue = await _context.Venues.FindAsync(venue.Id);

            Assert.That(updatedVenue!.IsRentable, Is.True);
        }

        // VC022: Toggle a nonexistent venue.
        [Test]
        public async Task VC022_ToggleRentable_NonexistentVenue_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController();

            // ACT
            var result = await controller.ToggleRentable(999);

            // ASSERT
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // ------------------------------------------------
        // DELETE GET TESTS
        // ------------------------------------------------

        // VC023: Display the Delete confirmation page.
        [Test]
        public async Task VC023_Delete_Get_ExistingVenue_ReturnsView()
        {
            // ARRANGE
            var venue = await AddVenueAsync(CreateValidVenue());
            var controller = CreateController();

            // ACT
            var result = await controller.Delete(venue.Id);

            // ASSERT
            var viewResult = result as ViewResult;

            Assert.That(viewResult, Is.Not.Null);
            Assert.That(viewResult!.Model, Is.InstanceOf<Venue>());
        }

        // VC024: Delete with null ID.
        [Test]
        public async Task VC024_Delete_Get_NullId_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController();

            // ACT
            var result = await controller.Delete(null);

            // ASSERT
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // VC025: Delete a nonexistent venue.
        [Test]
        public async Task VC025_Delete_Get_NonexistentVenue_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController();

            // ACT
            var result = await controller.Delete(999);

            // ASSERT
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        // ------------------------------------------------
        // DELETE CONFIRMED TESTS
        // ------------------------------------------------

        // VC026: Delete a venue without bookings.
        [Test]
        public async Task VC026_DeleteConfirmed_VenueWithoutBookings_DeletesVenue()
        {
            // ARRANGE
            var venue = await AddVenueAsync(CreateValidVenue());
            var controller = CreateController();

            // ACT
            var result = await controller.DeleteConfirmed(venue.Id);

            // ASSERT
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var deletedVenue = await _context.Venues.FindAsync(venue.Id);

            Assert.That(deletedVenue, Is.Null);
        }

        // VC027: Prevent deleting a venue that has bookings.
        [Test]
        public async Task VC027_DeleteConfirmed_VenueWithBookings_PreventsDeletion()
        {
            // ARRANGE
            var venue = await AddVenueAsync(CreateValidVenue());

            var booking = new Booking
            {
                UserAccountId = 1,
                VenueId = venue.Id,
                RequestingPartyOrOrg = "Computer Science Organization",
                PersonInCharge = "Juan Dela Cruz",
                Position = "President",
                ContactNumber = "09123456789",
                NatureOfActivity = NatureOfActivity.AcademicRequirement,
                EventTitle = "Programming Seminar",
                Purpose = "Educational activity",
                StartDateTime = DateTime.Now.AddDays(10),
                EndDateTime = DateTime.Now.AddDays(10).AddHours(3),
                ExpectedAttendees = 100,
                EstimatedVenueRentalFee = 5000m,
                Status = BookingStatus.Pending
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var controller = CreateController();

            // ACT
            var result = await controller.DeleteConfirmed(venue.Id);

            // ASSERT
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var existingVenue = await _context.Venues.FindAsync(venue.Id);

            Assert.That(existingVenue, Is.Not.Null);
            Assert.That(
                controller.TempData["ErrorMessage"],
                Is.Not.Null
            );
        }

        // VC028: Delete a nonexistent venue.
        [Test]
        public async Task VC028_DeleteConfirmed_NonexistentVenue_ReturnsNotFound()
        {
            // ARRANGE
            var controller = CreateController();

            // ACT
            var result = await controller.DeleteConfirmed(999);

            // ASSERT
            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }
    }
}