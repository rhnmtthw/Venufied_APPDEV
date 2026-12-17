using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Venufied_APPDEV.Services;
using Microsoft.AspNetCore.Authorization;

namespace Venufied_APPDEV.Controllers
{
    [Authorize(Roles = "Admin")]
    public class  VenuesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        public VenuesController(ApplicationDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // READ (With Search & Filter): GET /Venues?searchTerm=...&category=...&rentableOnly=true
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index(string? searchTerm, string? category, bool? rentableOnly)
        {
            var query = _context.Venues.AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = searchTerm.Trim();
                query = query.Where(v =>
                    v.Name.Contains(term) ||
                    v.Location.Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(v => v.Category == category);
            }

            if (rentableOnly == true)
            {
                query = query.Where(v => v.IsRentable);
            }

            var venues = await query
                .OrderBy(v => v.Name)
                .ToListAsync();

            ViewBag.Categories = await _context.Venues
                .Select(v => v.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            ViewData["SearchTerm"] = searchTerm;
            ViewData["SelectedCategory"] = category;
            ViewData["RentableOnly"] = rentableOnly ?? false;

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
            if (id != venue.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(venue);
            }

            var existingVenue = await _context.Venues.FindAsync(id);
            if (existingVenue == null)
            {
                return NotFound();
            }

            bool ratesChanged =
                existingVenue.DayInitialFourHoursFee != venue.DayInitialFourHoursFee ||
                existingVenue.DayExtensionHourlyRate != venue.DayExtensionHourlyRate ||
                existingVenue.NightInitialFourHoursFee != venue.NightInitialFourHoursFee ||
                existingVenue.NightExtensionHourlyRate != venue.NightExtensionHourlyRate;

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

            // 2. If any rate changed, alert unique requesters with upcoming active bookings
            if (ratesChanged)
            {
                var affectedUsers = await _context.Bookings
                    .Include(b => b.UserAccount)
                    .Where(b => b.VenueId == existingVenue.Id
                        && b.Status != BookingStatus.Rejected
                        && b.Status != BookingStatus.Cancelled
                        && b.StartDateTime >= DateTime.Now
                        && b.UserAccount != null)
                    .Select(b => b.UserAccount!)
                    .ToListAsync();

                var uniqueRequesters = affectedUsers
                    .GroupBy(u => u.Id)
                    .Select(g => g.First())
                    .ToList();

                if (uniqueRequesters.Any())
                {
                    foreach (var user in uniqueRequesters)
                    {
                        _context.Notifications.Add(new Notification
                        {
                            UserAccountId = user.Id,
                            Title = "Venue Rates Updated",
                            Message = $"Rental rates for {existingVenue.Name} were updated by FAMO. Please check your upcoming booking details.",
                            LinkUrl = "/Bookings/Index"
                        });
                    }

                    await _context.SaveChangesAsync();

                    try
                    {
                        foreach (var user in uniqueRequesters)
                        {
                            await _emailService.SendVenueRateChangeEmailAsync(
                                user.Email,
                                user.FullName,
                                existingVenue.Name,
                                existingVenue.DayInitialFourHoursFee,
                                existingVenue.DayExtensionHourlyRate,
                                existingVenue.NightInitialFourHoursFee,
                                existingVenue.NightExtensionHourlyRate);
                        }

                        TempData["SuccessMessage"] = $"Venue updated and rate-change alert sent to {uniqueRequesters.Count} requester(s).";
                    }
                    catch
                    {
                        TempData["WarningMessage"] = "Venue rates updated, but one or more email alerts could not be sent.";
                    }
                }
                else
                {
                    TempData["SuccessMessage"] = "Venue updated successfully.";
                }
            }
            else
            {
                TempData["SuccessMessage"] = "Venue updated successfully.";
            }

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