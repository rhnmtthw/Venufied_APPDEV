using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Venufied_APPDEV.Services;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Venufied_APPDEV.Controllers
{
    [Authorize]
    public class BookingsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IBookingService _bookingService;
        private readonly IWebHostEnvironment _env;
        private readonly IEmailService _emailService;

        public BookingsController(ApplicationDbContext context, IBookingService bookingService, IWebHostEnvironment env, IEmailService emailService)
        {
            _context = context;
            _bookingService = bookingService;
            _env = env;
            _emailService = emailService;
        }

        // READ (My Bookings + Search & Status Filter + FAMO Quick Stats)
        // GET /Bookings?searchTerm=...&status=Pending
        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm, BookingStatus? status)
        {
            var query = _context.Bookings
                .Include(b => b.Venue)
                .Include(b => b.UserAccount)
                .AsQueryable();

            if (!User.IsInRole("Admin"))
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdClaim, out int currentUserId))
                {
                    return Forbid();
                }

                query = query.Where(b => b.UserAccountId == currentUserId);
            }

            if (status.HasValue)
            {
                query = query.Where(b => b.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = searchTerm.Trim();
                query = query.Where(b =>
                    b.EventTitle.Contains(term) ||
                    b.RequestingPartyOrOrg.Contains(term) ||
                    (b.Venue != null && b.Venue.Name.Contains(term)) ||
                    (b.UserAccount != null && b.UserAccount.FullName.Contains(term)));
            }

            var bookings = await query
                .OrderByDescending(b => b.Id)
                .ToListAsync();

            if (User.IsInRole("Admin"))
            {
                ViewBag.PendingCount = await _context.Bookings
                    .CountAsync(b => b.Status == BookingStatus.Pending);

                ViewBag.ApprovedCount = await _context.Bookings
                    .CountAsync(b => b.Status == BookingStatus.Approved);

                ViewBag.FlaggedWarningsCount = await _context.Bookings
                    .CountAsync(b =>
                        (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Approved) &&
                        (b.HasScheduleConflictWarning || b.HasCapacityWarning));

                ViewBag.RentableVenuesCount = await _context.Venues
                    .CountAsync(v => v.IsRentable);
            }

            ViewData["SearchTerm"] = searchTerm;
            ViewData["SelectedStatus"] = status;

            return View(bookings);
        }

        // READ (Single Booking): GET /Bookings/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var booking = await _context.Bookings
                .Include(b => b.Venue)
                .Include(b => b.UserAccount)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin"))
            {
                var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdClaim, out int currentUserId) || booking.UserAccountId != currentUserId)
                {
                    return Forbid();
                }
            }

            return View(booking);
        }

        // CREATE (Show Form): GET /Bookings/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadRentableVenuesDropdownAsync();
            return View();
        }

        // Helper: Loads ONLY rentable venues into ViewBag for the dropdown
        private async Task LoadRentableVenuesDropdownAsync(int? selectedVenueId = null)
        {
            var rentableVenues = await _context.Venues
                .Where(v => v.IsRentable)
                .OrderBy(v => v.Name)
                .ToListAsync();

            ViewBag.VenueId = new SelectList(rentableVenues, "Id", "Name", selectedVenueId);
        }

        // LIVE FEE PREVIEW (JSON): GET /Bookings/PreviewFee?venueId=2&start=...&end=...
        [HttpGet]
        public async Task<IActionResult> PreviewFee(int venueId, DateTime start, DateTime end)
        {
            var venue = await _context.Venues
                .FirstOrDefaultAsync(v => v.Id == venueId && v.IsRentable);

            if (venue == null)
            {
                return Json(new
                {
                    isValid = false,
                    estimatedFee = 0m,
                    errorMessage = "Please select a valid, rentable PUP venue."
                });
            }

            var feeResult = _bookingService.CalculateEstimatedVenueFee(venue, start, end);

            return Json(new
            {
                isValid = feeResult.IsValid,
                estimatedFee = feeResult.EstimatedFee,
                errorMessage = feeResult.ErrorMessage
            });
        }

        // LIVE CONFLICT & SMART RECOMMENDATIONS
        [HttpGet]
        public async Task<IActionResult> CheckConflict(
            int venueId,
            DateTime start,
            DateTime end,
            int expectedAttendees = 1)
        {
            if (venueId <= 0 || end <= start)
            {
                return Json(new
                {
                    hasAnyConflict = false,
                    conflictMessage = (string?)null,
                    sameVenueFreeSlots = Array.Empty<object>(),
                    alternativeVenues = Array.Empty<object>()
                });
            }

            int attendees = expectedAttendees < 1 ? 1 : expectedAttendees;

            var result = await _bookingService.CheckConflictAndRecommendationsAsync(
                venueId, start, end, attendees);

            return Json(new
            {
                hasAnyConflict = result.HasAnyConflict,
                hasApprovedConflict = result.HasApprovedConflict,
                hasPendingConflict = result.HasPendingConflict,
                hasBlockingCalendarEvent = result.HasBlockingCalendarEvent,
                conflictMessage = result.ConflictMessage,
                sameVenueFreeSlots = result.SameVenueFreeSlots.Select(s => new
                {
                    start = s.Start.ToString("yyyy-MM-ddTHH:mm"),
                    end = s.End.ToString("yyyy-MM-ddTHH:mm"),
                    displayRange = s.DisplayRange
                }),
                alternativeVenues = result.AlternativeVenues.Select(v => new
                {
                    venueId = v.VenueId,
                    venueName = v.VenueName,
                    category = v.Category,
                    location = v.Location,
                    capacity = v.Capacity,
                    amenity = v.Amenity,
                    estimatedFee = v.EstimatedFee
                })
            });
        }

        // CREATE (Save Booking + PDF Upload): POST /Bookings/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Booking booking, IFormFile? endorsementPdf)
        {
            // 1. Validate PDF attachment (If there's any uploaded file)
            if (endorsementPdf == null || endorsementPdf.Length == 0)
            {
                ModelState.AddModelError("EndorsementPdfPath", "Please upload your signed endorsement & undertaking PDF.");
            }
            else if (!Path.GetExtension(endorsementPdf.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("EndorsementPdfPath", "Only PDF (.pdf) files are allowed.");
            }

            // 2. Verify chosen venue exists and is rentable
            var venue = await _context.Venues.FirstOrDefaultAsync(v => v.Id == booking.VenueId && v.IsRentable);
            if (venue == null)
            {
                ModelState.AddModelError("VenueId", "Please select a valid, rentable PUP venue.");
            }

            // 3. Calculate estimated venue fee & check PUP 7-hour / night rules
            if (venue != null)
            {
                var feeResult = _bookingService.CalculateEstimatedVenueFee(venue, booking.StartDateTime, booking.EndDateTime);
                if (!feeResult.IsValid)
                {
                    ModelState.AddModelError("EndDateTime", feeResult.ErrorMessage!);
                }
                else
                {
                    booking.EstimatedVenueRentalFee = feeResult.EstimatedFee;
                    booking.FinalTotalFee = feeResult.EstimatedFee;
                }
            }

            // 4. Stop and show errors if anything failed above
            if (!ModelState.IsValid)
            {
                await LoadRentableVenuesDropdownAsync(booking.VenueId);
                return View(booking);
            }

            // 5. Save the PDF to wwwroot/uploads/endorsements with a unique filename
            string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "endorsements");
            Directory.CreateDirectory(uploadsFolder);

            string uniqueFileName = $"{Guid.NewGuid()}.pdf";
            string physicalPath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(physicalPath, FileMode.Create))
            {
                await endorsementPdf!.CopyToAsync(stream);
            }

            booking.EndorsementPdfPath = $"/uploads/endorsements/{uniqueFileName}";

            // 6. Evaluate schedule, holiday, and capacity warnings
            var warningResult = await _bookingService.EvaluateBookingWarningsAsync(
                venue!, booking.StartDateTime, booking.EndDateTime, booking.ExpectedAttendees);

            booking.HasScheduleConflictWarning = warningResult.HasScheduleConflict;
            booking.HasCapacityWarning = warningResult.HasCapacityWarning;

            if (warningResult.WarningMessages.Any())
            {
                TempData["WarningMessage"] = string.Join(" ", warningResult.WarningMessages);
            }

            // 7. Set initial status & timestamps, then save to SQL Server
            booking.Status = BookingStatus.Pending;
            booking.CreatedAtUtc = DateTime.UtcNow;

            // Stamp the logged-in user's ID from their "VenufiedCookie" claim
            string? userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int currentUserId))
            {
                return Challenge();
            }

            booking.UserAccountId = currentUserId;

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            // Notify all FAMO Admins about the new booking request
            var adminIds = await _context.UserAccounts
                .Where(u => u.Role == UserRole.Admin)
                .Select(u => u.Id)
                .ToListAsync();

            foreach (var adminId in adminIds)
            {
                _context.Notifications.Add(new Notification
                {
                    UserAccountId = adminId,
                    Title = "New Booking Request",
                    Message = $"{booking.RequestingPartyOrOrg} requested {venue!.Name} for \"{booking.EventTitle}\" on {booking.StartDateTime:MMM dd, yyyy}.",
                    LinkUrl = $"/Bookings/Details/{booking.Id}"
                });
            }

            if (adminIds.Count > 0)
            {
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // SELF-CANCEL (Requester): POST /Bookings/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            string? userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isParsedUser = int.TryParse(userIdClaim, out int currentUserId);
            bool isAdmin = User.IsInRole("Admin");

            if (!isParsedUser || (booking.UserAccountId != currentUserId && !isAdmin))
            {
                return Forbid();
            }

            if (booking.Status == BookingStatus.Cancelled || booking.Status == BookingStatus.Rejected)
            {
                TempData["ErrorMessage"] = "This booking is already cancelled or rejected.";
                return RedirectToAction(nameof(Index));
            }

            // Requester can only self-cancel at least 48 hours before StartDateTime
            TimeSpan timeUntilStart = booking.StartDateTime - DateTime.Now;
            if (timeUntilStart.TotalHours < 48)
            {
                TempData["ErrorMessage"] = "Self-cancellation is only allowed at least 48 hours before the scheduled start time. Please contact FAMO directly.";
                return RedirectToAction(nameof(Index));
            }

            booking.Status = BookingStatus.Cancelled;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Booking cancelled successfully.";
            return RedirectToAction(nameof(Index));
        }

        // FAMO APPROVE: POST /Bookings/Approve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(
            int id,
            decimal? assessedEnergyFee,
            bool waiveVenueRental = false,
            bool waiveEnergyFee = false,
            string? famoRemarks = null)
        {
            var booking = await _context.Bookings
                .Include(b => b.UserAccount)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            if (booking.Status == BookingStatus.Cancelled)
            {
                TempData["ErrorMessage"] = "Cannot approve a booking that was already cancelled.";
                return RedirectToAction(nameof(Index));
            }

            booking.IsVenueRentalWaived = waiveVenueRental;
            booking.IsEnergyFeeWaived = waiveEnergyFee;
            booking.AssessedEnergyFee = assessedEnergyFee ?? 0m;

            decimal effectiveVenueFee = booking.IsVenueRentalWaived ? 0m : booking.EstimatedVenueRentalFee;
            decimal effectiveEnergyFee = booking.IsEnergyFeeWaived ? 0m : (booking.AssessedEnergyFee ?? 0m);

            booking.FinalTotalFee = effectiveVenueFee + effectiveEnergyFee;
            booking.FamoRemarks = string.IsNullOrWhiteSpace(famoRemarks) ? null : famoRemarks.Trim();
            booking.Status = BookingStatus.Approved;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            // Drop an in-app notification into the requester's mailbox
            _context.Notifications.Add(new Notification
            {
                UserAccountId = booking.UserAccountId,
                Title = "Booking Approved",
                Message = $"Your booking for \"{booking.EventTitle}\" at {booking.Venue?.Name ?? "your chosen venue"} was approved. Final fee: ₱{booking.FinalTotalFee:N2}.",
                LinkUrl = $"/Bookings/Details/{booking.Id}"
            });

            await _context.SaveChangesAsync();

            if (booking.UserAccount != null && booking.Venue != null)
            {
                try
                {
                    await _emailService.SendBookingStatusEmailAsync(
                        booking.UserAccount.Email,
                        booking.UserAccount.FullName,
                        booking.EventTitle,
                        booking.Venue.Name,
                        booking.StartDateTime,
                        booking.EndDateTime,
                        booking.Status.ToString(),
                        booking.FinalTotalFee,
                        booking.FamoRemarks);

                    TempData["SuccessMessage"] = $"Booking #{booking.Id} approved and email alert sent.";
                }
                catch
                {
                    TempData["WarningMessage"] = $"Booking #{booking.Id} approved, but the email alert could not be sent.";
                }
            }
            else
            {
                TempData["SuccessMessage"] = $"Booking #{booking.Id} approved.";
            }

            return RedirectToAction(nameof(Index));
        }

        // FAMO REJECT: POST /Bookings/Reject/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reject(int id, string? famoRemarks)
        {
            var booking = await _context.Bookings
                .Include(b => b.UserAccount)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(famoRemarks))
            {
                TempData["ErrorMessage"] = "Please enter FAMO remarks explaining why this booking is being rejected.";
                return RedirectToAction(nameof(Details), new { id });
            }

            booking.Status = BookingStatus.Rejected;
            booking.FamoRemarks = famoRemarks.Trim();
            booking.UpdatedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // 1. Gather the exact same rule-based recommendations from BookingService
            var freeSlots = await _bookingService.GetFreeSlotsAsync(
                booking.VenueId, booking.StartDateTime.Date);

            var altVenues = await _bookingService.GetAlternativeVenuesAsync(
                booking.StartDateTime,
                booking.EndDateTime,
                booking.ExpectedAttendees,
                excludeVenueId: booking.VenueId);

            // 2. Build a short, readable summary (top 3 slots + top 3 alternative venues)
            var suggestionParts = new List<string>();

            if (freeSlots.Any())
            {
                string slotsText = string.Join(", ", freeSlots.Take(3).Select(s => s.DisplayRange));
                suggestionParts.Add($"Other free times at {booking.Venue?.Name ?? "this venue"}: {slotsText}");
            }

            if (altVenues.Any())
            {
                string venuesText = string.Join(", ", altVenues.Take(3).Select(v => $"{v.VenueName} (cap. {v.Capacity}, ₱{v.EstimatedFee:N0})"));
                suggestionParts.Add($"Available alternative venues: {venuesText}");
            }

            string? recommendationsSummary = suggestionParts.Any()
                ? string.Join(" | ", suggestionParts)
                : null;

            // 3. Drop an in-app notification into the requester's mailbox with recommendations
            string notifMessage = $"Your booking for \"{booking.EventTitle}\" at {booking.Venue?.Name ?? "your chosen venue"} was rejected. Remarks: {booking.FamoRemarks}";
            if (!string.IsNullOrWhiteSpace(recommendationsSummary))
            {
                notifMessage += $" — {recommendationsSummary}";
            }

            _context.Notifications.Add(new Notification
            {
                UserAccountId = booking.UserAccountId,
                Title = "Booking Rejected",
                Message = notifMessage,
                LinkUrl = $"/Bookings/Details/{booking.Id}"
            });

            await _context.SaveChangesAsync();

            // 4. Send the rejection email with the same recommendations
            if (booking.UserAccount != null && booking.Venue != null)
            {
                try
                {
                    await _emailService.SendBookingStatusEmailAsync(
                        booking.UserAccount.Email,
                        booking.UserAccount.FullName,
                        booking.EventTitle,
                        booking.Venue.Name,
                        booking.StartDateTime,
                        booking.EndDateTime,
                        booking.Status.ToString(),
                        null,
                        booking.FamoRemarks,
                        recommendationsSummary);

                    TempData["SuccessMessage"] = $"Booking #{booking.Id} rejected and email alert sent.";
                }
                catch
                {
                    TempData["WarningMessage"] = $"Booking #{booking.Id} rejected, but the email alert could not be sent.";
                }
            }
            else
            {
                TempData["SuccessMessage"] = $"Booking #{booking.Id} rejected.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}