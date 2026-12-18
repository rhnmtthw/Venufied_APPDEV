using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Microsoft.AspNetCore.Authorization;

namespace Venufied_APPDEV.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CalendarEventsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CalendarEventsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // READ: GET /CalendarEvents
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var events = await _context.CalendarEvents
                .Include(c => c.Venue)
                .OrderBy(c => c.StartDateTime)
                .ToListAsync();

            return View(events);
        }

        // READ (Single Event): GET /CalendarEvents/Details/5
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var calendarEvent = await _context.CalendarEvents
                .Include(c => c.Venue)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (calendarEvent == null)
            {
                return NotFound();
            }

            return View(calendarEvent);
        }

        // UNIFIED CALENDAR FEED: GET /CalendarEvents/GetUnifiedCalendarEvents
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetUnifiedCalendarEvents(DateTime? start, DateTime? end, int? venueId)
        {
            var eventsQuery = _context.CalendarEvents
                .Include(e => e.Venue)
                .AsQueryable();

            if (start.HasValue)
            {
                eventsQuery = eventsQuery.Where(e => e.EndDateTime >= start.Value);
            }

            if (end.HasValue)
            {
                eventsQuery = eventsQuery.Where(e => e.StartDateTime <= end.Value);
            }

            if (venueId.HasValue)
            {
                eventsQuery = eventsQuery.Where(e => e.VenueId == null || e.VenueId == venueId.Value);
            }

            var calendarEvents = await eventsQuery.ToListAsync();

            var bookingsQuery = _context.Bookings
                .Include(b => b.Venue)
                .Where(b => b.Status == BookingStatus.Confirmed)
                .AsQueryable();

            if (start.HasValue)
            {
                bookingsQuery = bookingsQuery.Where(b => b.EndDateTime >= start.Value);
            }

            if (end.HasValue)
            {
                bookingsQuery = bookingsQuery.Where(b => b.StartDateTime <= end.Value);
            }

            if (venueId.HasValue)
            {
                bookingsQuery = bookingsQuery.Where(b => b.VenueId == venueId.Value);
            }

            var approvedBookings = await bookingsQuery.ToListAsync();

            var unifiedFeed = new List<object>();

            foreach (var ev in calendarEvents)
            {
                bool isHoliday = ev.EventType.ToString() == "Holiday";

                unifiedFeed.Add(new
                {
                    id = $"event-{ev.Id}",
                    title = ev.Venue != null ? $"{ev.Title} ({ev.Venue.Name})" : ev.Title,
                    start = ev.StartDateTime,
                    end = ev.EndDateTime,
                    color = isHoliday ? "#dc3545" : "#0d6efd", 
                    category = ev.EventType.ToString(),
                    venueName = ev.Venue != null ? ev.Venue.Name : "All PUP Campuses / Venues",
                    blocksVenues = ev.BlocksVenues,
                    description = ev.Description
                });
            }

            foreach (var booking in approvedBookings)
            {
                string venueName = booking.Venue?.Name ?? "Venue";

                unifiedFeed.Add(new
                {
                    id = $"booking-{booking.Id}",
                    title = $"{venueName}: {booking.EventTitle}",
                    start = booking.StartDateTime,
                    end = booking.EndDateTime,
                    color = "#198754", 
                    category = "ApprovedBooking",
                    venueName = venueName,
                    blocksVenues = true,
                    description = $"Reserved by {booking.RequestingPartyOrOrg}"
                });
            }

            return Json(unifiedFeed);
        }

        // CREATE (Show Form): GET /CalendarEvents/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadVenuesDropdownAsync();
            return View();
        }

        // CREATE (Save Form): POST /CalendarEvents/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CalendarEvent calendarEvent)
        {
            if (calendarEvent.EndDateTime <= calendarEvent.StartDateTime)
            {
                ModelState.AddModelError("EndDateTime", "End date and time must be after the start date and time.");
            }

            if (!ModelState.IsValid)
            {
                await LoadVenuesDropdownAsync(calendarEvent.VenueId);
                return View(calendarEvent);
            }

            _context.CalendarEvents.Add(calendarEvent);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Helper: Loads all venues into ViewBag so the Create/Edit form can show a dropdown
        private async Task LoadVenuesDropdownAsync(int? selectedVenueId = null)
        {
            var venues = await _context.Venues
                .OrderBy(v => v.Name)
                .ToListAsync();

            ViewBag.VenueId = new SelectList(venues, "Id", "Name", selectedVenueId);
        }

        // UPDATE (Show Pre-filled Form): GET /CalendarEvents/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var calendarEvent = await _context.CalendarEvents.FindAsync(id);
            if (calendarEvent == null)
            {
                return NotFound();
            }

            await LoadVenuesDropdownAsync(calendarEvent.VenueId);
            return View(calendarEvent);
        }

        // UPDATE (Save Changes): Post /CalendarEvents/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CalendarEvent calendarEvent)
        {
            if (id != calendarEvent.Id)
            {
                return NotFound();
            }

            if (calendarEvent.EndDateTime <= calendarEvent.StartDateTime)
            {
                ModelState.AddModelError("EndDateTime", "End date and time must be after the start date and time.");
            }

            if (!ModelState.IsValid)
            {
                await LoadVenuesDropdownAsync(calendarEvent.VenueId);
                return View(calendarEvent);
            }

            var existingEvent = await _context.CalendarEvents.FindAsync(id);
            if (existingEvent == null)
            {
                return NotFound();
            }

            existingEvent.Title = calendarEvent.Title;
            existingEvent.EventType = calendarEvent.EventType;
            existingEvent.Description = calendarEvent.Description;
            existingEvent.StartDateTime = calendarEvent.StartDateTime;
            existingEvent.EndDateTime = calendarEvent.EndDateTime;
            existingEvent.BlocksVenues = calendarEvent.BlocksVenues;
            existingEvent.VenueId = calendarEvent.VenueId;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // DELETE (Show Confirmation Page): GET /CalendarEvents/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var calendarEvent = await _context.CalendarEvents
                .Include(c => c.Venue)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (calendarEvent == null)
            {
                return NotFound();
            }

            return View(calendarEvent);
        }

        //DELETE (Actually Remove): POST /CalendarEvents/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var calendarEvent = await _context.CalendarEvents.FindAsync(id);
            if (calendarEvent == null)
            {
                return NotFound();
            }

            _context.CalendarEvents.Remove(calendarEvent);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}