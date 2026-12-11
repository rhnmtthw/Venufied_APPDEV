using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Microsoft.AspNetCore.Authorization;

namespace Venufied_APPDEV.Controllers
{
    [Authorize(Roles = "Admin")]
    public class  VenuesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VenuesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [AllowAnonymous]
        // READ: Get /Venues
        public async Task<IActionResult> Index()
        {
            var venues = await _context.Venues
                .OrderBy(v => v.Name)
                .ToListAsync();

            return View(venues);
        }

        // CREATE (Show Form): GET /Venues/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // CREATE (Save Form): POST /Venues/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Venue venue)
        {
            if (!ModelState.IsValid)
            {
                return View(venue);
            }

            venue.UpdatedAtUtc = DateTime.UtcNow;

            _context.Venues.Add(venue);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // READ (Single Venue): GET /Venues/Details/5
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venue = await _context.Venues.FindAsync(id);
            if(venue == null)
            {
                return NotFound();
            }

            return View(venue);
        }

        // UPDATE (Show Pre-filled Form): Get /Venues/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venue = await _context.Venues.FindAsync(id);
            if (venue == null)
            {
                return NotFound();
            }
            return View(venue);
        }

        // UPDATE (Save Changes): POST /Venues/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Venue venue)
        {
            if(id != venue.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(venue);
            }

            var existingVenue = await _context.Venues.FindAsync(id);
            if(existingVenue == null)
            {
                return NotFound();
            }

            existingVenue.Name = venue.Name;
            existingVenue.Category = venue.Category;
            existingVenue.Location = venue.Location;
            existingVenue.Capacity = venue.Capacity;
            existingVenue.Amenity = venue.Amenity;
            existingVenue.Guidelines = venue.Guidelines;
            existingVenue.DayInitialFourHoursFee = venue.DayInitialFourHoursFee;
            existingVenue.DayExtensionHourlyRate = venue.DayExtensionHourlyRate;
            existingVenue.NightInitialFourHoursFee = venue.NightInitialFourHoursFee;
            existingVenue.NightExtensionHourlyRate = venue.NightExtensionHourlyRate;
            existingVenue.IsRentable = venue.IsRentable;
            existingVenue.UpdatedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // SOFT DISABLE / ENABLE: POST /Venues/ToggleRentable/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleRentable(int id)
        {
            var venue = await _context.Venues.FindAsync(id);
            if (venue == null)
            {
                return NotFound();
            }

            venue.IsRentable = !venue.IsRentable;
            venue.UpdatedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var venue = await _context.Venues.FindAsync(id);
            if (venue == null)
            {
                return NotFound();
            }

            return View(venue);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var venue = await _context.Venues.FindAsync(id);
            if (venue == null)
            {
                return NotFound();
            }

            bool hasBookings = await _context.Bookings.AnyAsync(b => b.VenueId == id);
            if (hasBookings)
            {
                TempData["ErrorMessage"] = "This venue cannot be deleted because it has existing bookings. Mark it as not Rentable instead.";
                return RedirectToAction(nameof(Index));
            }

            _context.Venues.Remove(venue);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}