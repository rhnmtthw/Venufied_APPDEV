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
        private readonly IFamoPdfService _famoPdfService;
        private readonly IDashboardService _dashboardService;

        public BookingsController(ApplicationDbContext context, IBookingService bookingService, IWebHostEnvironment env, IEmailService emailService, IFamoPdfService famoPdfService, IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
            _context = context;
            _bookingService = bookingService;
            _env = env;
            _emailService = emailService;
            _famoPdfService = famoPdfService;
        }

        // READ (My Bookings + Search & Status Filter + FAMO Quick Stats)
        // GET /Bookings?searchTerm=...&status=Pending&venueId=3&queue=ToAssess
        [HttpGet]
        public async Task<IActionResult> Index(string? searchTerm, BookingStatus? status, int? venueId, BookingQueue? queue)
        {
            bool isAdmin = User.IsInRole("Admin");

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

            if (venueId.HasValue)
            {
                query = query.Where(b => b.VenueId == venueId.Value);
            }

            // Dashboard links: the rule for each queue lives in DashboardService
            if (isAdmin && queue.HasValue)
            {
                query = await _dashboardService.ApplyQueueAsync(query, queue.Value, DateTime.Now);
                ViewData["QueueLabel"] = _dashboardService.GetQueueLabel(queue.Value);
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
                // "Pending" here means every request still in progress, not just newly submitted ones
                ViewBag.PendingCount = await _context.Bookings
                    .CountAsync(b => b.Status == BookingStatus.Pending
                                  || b.Status == BookingStatus.Endorsed
                                  || b.Status == BookingStatus.Assessed
                                  || b.Status == BookingStatus.Paid);

                ViewBag.ApprovedCount = await _context.Bookings
                    .CountAsync(b => b.Status == BookingStatus.Confirmed);

                ViewBag.FlaggedWarningsCount = await _context.Bookings
                    .CountAsync(b =>
                        b.Status != BookingStatus.Rejected &&
                        b.Status != BookingStatus.Cancelled &&
                        (b.HasScheduleConflictWarning || b.HasCapacityWarning));

                ViewBag.RentableVenuesCount = await _context.Venues
                    .CountAsync(v => v.IsRentable);

                // FAMO sees overlapping requests for the chosen venue. FAMO picks the winner, not the system
                if (venueId.HasValue)
                {
                    ViewBag.ConflictGroups = await _dashboardService.GetConflictGroupsAsync(venueId.Value);
                }
            }

            // Venue filter dropdown, plus the stage order and labels used to group the list
            var venues = await _context.Venues.OrderBy(v => v.Name).ToListAsync();
            ViewBag.VenueOptions = new SelectList(venues, "Id", "Name", venueId);
            ViewBag.SelectedVenueName = venues.FirstOrDefault(v => v.Id == venueId)?.Name;
            ViewBag.StageOrder = _dashboardService.GetStageOrder();
            ViewBag.StageLabels = Enum.GetValues<BookingStatus>()
                .ToDictionary(s => s, s => _dashboardService.GetStageLabel(s));

            ViewData["SearchTerm"] = searchTerm;
            ViewData["SelectedStatus"] = status;
            ViewData["SelectedVenueId"] = venueId;
            ViewData["SelectedQueue"] = queue;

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
                .Include(b => b.EquipmentItems)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            string? userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isOwner = int.TryParse(userIdClaim, out int currentUserId) && booking.UserAccountId == currentUserId;
            bool isAdmin = User.IsInRole("Admin");

            if (!isOwner && !isAdmin)
            {
                return Forbid();
            }

            // Tell the view which buttons and forms to show
            ViewBag.CancellationDeadline = _bookingService.GetCancellationDeadline(booking);
            ViewBag.CanUserCancel = isOwner && _bookingService.CanUserCancel(booking, DateTime.Now);
            ViewBag.CanEdit = isOwner && _bookingService.CanUserEdit(booking);
            ViewBag.CanDelete = isOwner && _bookingService.CanUserDelete(booking);
            ViewBag.CanSubmitPayment = isOwner && _bookingService.CanSubmitPayment(booking);

            ViewBag.CanReturnForReupload = isAdmin && _bookingService.CanReturnForReupload(booking);
            ViewBag.CanAssessFees = isAdmin && _bookingService.CanAssessFees(booking);
            ViewBag.CanVerifyPayment = isAdmin && _bookingService.CanVerifyPayment(booking);
            ViewBag.CanConfirm = isAdmin && _bookingService.CanConfirm(booking);
            ViewBag.CanReject = isAdmin && _bookingService.CanReject(booking);

            // While FAMO can still act on this booking, show who else wants the slot
            if (isAdmin && _bookingService.CanReject(booking))
            {
                var competingRequests = await _bookingService.GetCompetingRequestsAsync(booking);
                ViewBag.CompetingPendingBookings = competingRequests.OrderBy(b => b.CreatedAtUtc).ToList();
                ViewBag.HasApprovedOverlap = await _bookingService.HasConfirmedOverlapAsync(booking);
            }

            return View(booking);
        }

        // DOWNLOAD PRE-FILLED 2-PAGE FAMO PDF: GET /Bookings/DownloadFamoForm/5
        // ?inline=true shows it in the browser instead (used by the FAMO split-screen PDF viewer)
        [HttpGet]
        public async Task<IActionResult> DownloadFamoForm(int id, bool inline = false)
        {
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

            byte[] pdfBytes = _famoPdfService.GenerateFamoPacketPdf(booking);
            string fileName = $"FaMO_Venue_Request_Booking_{booking.Id}.pdf";

            if (inline)
            {
                // No file name means no "attachment" header, so the browser displays it
                return File(pdfBytes, "application/pdf");
            }

            return File(pdfBytes, "application/pdf", fileName);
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

        // Helper: Builds the Feature 4 smart recommendations text for a rejected/displaced booking
        private async Task<string?> BuildRecommendationsSummaryAsync(Booking booking)
        {
            var freeSlots = await _bookingService.GetFreeSlotsAsync(
                booking.VenueId, booking.StartDateTime.Date);

            var altVenues = await _bookingService.GetAlternativeVenuesAsync(
                booking.StartDateTime,
                booking.EndDateTime,
                booking.ExpectedAttendees,
                excludeVenueId: booking.VenueId);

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

            return suggestionParts.Any()
                ? string.Join(" | ", suggestionParts)
                : null;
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

        // CREATE (Save Booking + Equipment List — NO upfront PDF)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Booking booking,
            string[]? equipNames,
            int[]? equipWattages,
            decimal[]? equipHours)
        {
            // 1. Validate required Section 2 endorsers/approvers based on NatureOfActivity
            ValidateRequiredEndorsers(booking);

            // 2. Verify chosen venue exists and is rentable
            var venue = await _context.Venues
                .FirstOrDefaultAsync(v => v.Id == booking.VenueId && v.IsRentable);
            if (venue == null)
            {
                ModelState.AddModelError("VenueId", "Please select a valid, rentable PUP venue.");
            }

            // 3. Calculate ESTIMATED venue rental fee & check PUP 7-hour / night rules
            if (venue != null)
            {
                var feeResult = _bookingService.CalculateEstimatedVenueFee(
                    venue, booking.StartDateTime, booking.EndDateTime);

                if (!feeResult.IsValid)
                {
                    ModelState.AddModelError("EndDateTime", feeResult.ErrorMessage!);
                }
                else
                {
                    booking.EstimatedVenueRentalFee = feeResult.EstimatedFee;
                    booking.FinalTotalFee = null; // Final fees are set later by FAMO at the Assessed stage
                }
            }

            // 4. Stop and show errors if anything failed above
            if (!ModelState.IsValid)
            {
                await LoadRentableVenuesDropdownAsync(booking.VenueId);
                return View(booking);
            }

            // 5. Attach any electrical equipment items listed by the requester
            foreach (var item in BuildEquipmentItems(equipNames, equipWattages, equipHours))
            {
                booking.EquipmentItems.Add(item);
            }

            // 6. Evaluate schedule, holiday, and capacity warnings
            var warningResult = await _bookingService.EvaluateBookingWarningsAsync(
                venue!, booking.StartDateTime, booking.EndDateTime, booking.ExpectedAttendees);

            booking.HasScheduleConflictWarning = warningResult.HasScheduleConflict;
            booking.HasCapacityWarning = warningResult.HasCapacityWarning;

            if (warningResult.WarningMessages.Any())
            {
                TempData["WarningMessage"] = string.Join(" ", warningResult.WarningMessages);
            }

            // 7. Set initial status & stamp logged-in user ID
            booking.Status = BookingStatus.Pending;
            booking.CreatedAtUtc = DateTime.UtcNow;

            string? userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int currentUserId))
            {
                return Challenge();
            }

            booking.UserAccountId = currentUserId;

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            // 8. Notify all FAMO Admins about the new pending request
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

            TempData["SuccessMessage"] = "Booking submitted! Download your pre-filled FaMO PDF below, collect signatures, and upload both required PDFs.";
            TempData["BookingSubmitted"] = true;
            return RedirectToAction(nameof(Details), new { id = booking.Id });
        }

        // EDIT (Show Form): GET /Bookings/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.EquipmentItems)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            if (!IsBookingOwner(booking))
            {
                return Forbid();
            }

            if (!_bookingService.CanUserEdit(booking))
            {
                TempData["ErrorMessage"] = "A booking can only be edited before its signed PDFs are uploaded.";
                return RedirectToAction(nameof(Details), new { id });
            }

            await LoadRentableVenuesDropdownAsync(booking.VenueId);
            return View(booking);
        }

        // EDIT (Save Changes): POST /Bookings/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            Booking input,
            string[]? equipNames,
            int[]? equipWattages,
            decimal[]? equipHours)
        {
            // 1. Load the saved booking. "input" only holds what the user typed
            var booking = await _context.Bookings
                .Include(b => b.EquipmentItems)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            // 2. Check the owner and the stage
            if (!IsBookingOwner(booking))
            {
                return Forbid();
            }

            if (!_bookingService.CanUserEdit(booking))
            {
                TempData["ErrorMessage"] = "A booking can only be edited before its signed PDFs are uploaded.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 3. Check the input with the same rules as Create
            ValidateRequiredEndorsers(input);

            var venue = await _context.Venues
                .FirstOrDefaultAsync(v => v.Id == input.VenueId && v.IsRentable);

            decimal estimatedFee = 0m;
            if (venue == null)
            {
                ModelState.AddModelError("VenueId", "Please select a valid, rentable PUP venue.");
            }
            else
            {
                var feeResult = _bookingService.CalculateEstimatedVenueFee(
                    venue, input.StartDateTime, input.EndDateTime);

                if (!feeResult.IsValid)
                {
                    ModelState.AddModelError("EndDateTime", feeResult.ErrorMessage!);
                }

                estimatedFee = feeResult.EstimatedFee;
            }

            var equipmentItems = BuildEquipmentItems(equipNames, equipWattages, equipHours);

            if (venue == null || !ModelState.IsValid)
            {
                input.Id = id;
                input.EquipmentItems = equipmentItems;
                await LoadRentableVenuesDropdownAsync(input.VenueId);
                return View(input);
            }

            // 4. Copy only the fields a user may change. Status, fees and receipts are never taken from the form
            booking.RequestingPartyOrOrg = input.RequestingPartyOrOrg;
            booking.PersonInCharge = input.PersonInCharge;
            booking.Position = input.Position;
            booking.ContactNumber = input.ContactNumber;
            booking.NatureOfActivity = input.NatureOfActivity;
            booking.EventTitle = input.EventTitle;
            booking.Purpose = input.Purpose;
            booking.VenueId = input.VenueId;
            booking.StartDateTime = input.StartDateTime;
            booking.EndDateTime = input.EndDateTime;
            booking.ExpectedAttendees = input.ExpectedAttendees;
            booking.EndorserOrAdviserName = input.EndorserOrAdviserName;
            booking.SecondaryEndorserName = input.SecondaryEndorserName;
            booking.ApproverName = input.ApproverName;
            booking.EventHeadOrganizerName = input.EventHeadOrganizerName;
            booking.FacultyAdviserName = input.FacultyAdviserName;
            booking.DepartmentChairpersonName = input.DepartmentChairpersonName;
            booking.CollegeDeanName = input.CollegeDeanName;

            // Replace the old equipment list with the new one
            booking.EquipmentItems.Clear();
            foreach (var item in equipmentItems)
            {
                booking.EquipmentItems.Add(item);
            }

            // 5. Recalculate the estimate and warnings, ignoring this booking itself
            booking.EstimatedVenueRentalFee = estimatedFee;

            var warningResult = await _bookingService.EvaluateBookingWarningsAsync(
                venue, booking.StartDateTime, booking.EndDateTime, booking.ExpectedAttendees, ignoreBookingId: booking.Id);

            booking.HasScheduleConflictWarning = warningResult.HasScheduleConflict;
            booking.HasCapacityWarning = warningResult.HasCapacityWarning;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            // 6. Save
            await _context.SaveChangesAsync();

            if (warningResult.WarningMessages.Any())
            {
                TempData["WarningMessage"] = string.Join(" ", warningResult.WarningMessages);
            }

            TempData["SuccessMessage"] = "Booking updated. Download the FaMO form again, because your old copy has the previous details.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // DELETE (Permanent): POST /Bookings/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            if (!IsBookingOwner(booking))
            {
                return Forbid();
            }

            if (!_bookingService.CanUserDelete(booking))
            {
                TempData["ErrorMessage"] = "Only submitted or cancelled bookings without a payment can be deleted.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Remove notifications that would link to a page that no longer exists
            string detailsUrl = $"/Bookings/Details/{booking.Id}";
            var oldNotifications = await _context.Notifications
                .Where(n => n.LinkUrl == detailsUrl)
                .ToListAsync();

            _context.Notifications.RemoveRange(oldNotifications);
            _context.Bookings.Remove(booking); // Its equipment items are deleted with it (cascade)
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Booking \"{booking.EventTitle}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // Helper: True if the logged-in user made this booking
        private bool IsBookingOwner(Booking booking)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int currentUserId)
                && booking.UserAccountId == currentUserId;
        }

        // Helper: Turns the posted equipment rows into BookingEquipment items (shared by Create and Edit)
        private static List<BookingEquipment> BuildEquipmentItems(
            string[]? equipNames,
            int[]? equipWattages,
            decimal[]? equipHours)
        {
            var items = new List<BookingEquipment>();

            if (equipNames == null)
            {
                return items;
            }

            for (int i = 0; i < equipNames.Length; i++)
            {
                string name = (equipNames[i] ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue; // Skip blank rows
                }

                int wattage = (equipWattages != null && i < equipWattages.Length && equipWattages[i] > 0)
                    ? equipWattages[i]
                    : 1;

                decimal hours = (equipHours != null && i < equipHours.Length && equipHours[i] >= 0.5m)
                    ? equipHours[i]
                    : 1m;

                items.Add(new BookingEquipment
                {
                    ItemName = name,
                    Wattage = wattage,
                    HoursUsed = hours
                });
            }

            return items;
        }

        // UPLOAD 2 REQUIRED PDFs (Pending -> Endorsed)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadSignedForms(
            int id,
            IFormFile? approvedEventRequestPdf,
            IFormFile? signedFamoFormPdf)
        {
            var booking = await _context.Bookings
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            // Security check: Only the booking owner or a FAMO Admin can upload documents
            string? userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool isParsedUser = int.TryParse(userIdClaim, out int currentUserId);
            bool isAdmin = User.IsInRole("Admin");

            if (!isParsedUser || (booking.UserAccountId != currentUserId && !isAdmin))
            {
                return Forbid();
            }

            if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Endorsed)
            {
                TempData["ErrorMessage"] = "Documents can only be uploaded while a booking is Pending or Endorsed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // Require BOTH PDFs (10 MB limit each, .pdf only)
            string? eventReqError = ValidatePdfFile(approvedEventRequestPdf, "Approved Event Request PDF");
            string? famoFormError = ValidatePdfFile(signedFamoFormPdf, "Signed FaMO Form & Joint Certification PDF");

            if (eventReqError != null || famoFormError != null)
            {
                TempData["ErrorMessage"] = string.Join(" ", new[] { eventReqError, famoFormError }.Where(e => e != null));
                return RedirectToAction(nameof(Details), new { id });
            }

            // Save both PDFs into wwwroot/uploads/...
            booking.ApprovedEventRequestPdfPath = await SavePdfFileAsync(approvedEventRequestPdf!, "event-requests");
            booking.EndorsementPdfPath = await SavePdfFileAsync(signedFamoFormPdf!, "famo-forms");
            booking.Status = BookingStatus.Endorsed;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            // Notify FAMO Admins that both documents are ready for verification & fee assessment
            var adminIds = await _context.UserAccounts
                .Where(u => u.Role == UserRole.Admin)
                .Select(u => u.Id)
                .ToListAsync();

            foreach (var adminId in adminIds)
            {
                _context.Notifications.Add(new Notification
                {
                    UserAccountId = adminId,
                    Title = "Signed Forms Uploaded (Endorsed)",
                    Message = $"Booking #{booking.Id} (\"{booking.EventTitle}\" at {booking.Venue?.Name ?? "venue"}) now has both PDFs uploaded and is ready for FAMO assessment.",
                    LinkUrl = $"/Bookings/Details/{booking.Id}"
                });
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Both PDFs uploaded! Your booking is now Endorsed and waiting for FAMO fee assessment.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Helper: Enforces Section 2 required endorsers/approvers per NatureOfActivity
        private void ValidateRequiredEndorsers(Booking booking)
        {
            switch (booking.NatureOfActivity)
            {
                case NatureOfActivity.AdministrativeOffice:
                    if (string.IsNullOrWhiteSpace(booking.EndorserOrAdviserName))
                        ModelState.AddModelError(nameof(booking.EndorserOrAdviserName), "Office Director name is required for Administrative Office activities.");
                    if (string.IsNullOrWhiteSpace(booking.ApproverName))
                        ModelState.AddModelError(nameof(booking.ApproverName), "Concerned Vice President name is required.");
                    break;

                case NatureOfActivity.AcademicRequirement:
                    if (string.IsNullOrWhiteSpace(booking.EndorserOrAdviserName))
                        ModelState.AddModelError(nameof(booking.EndorserOrAdviserName), "Department Chairperson name is required for Academic Requirements.");
                    if (string.IsNullOrWhiteSpace(booking.SecondaryEndorserName))
                        ModelState.AddModelError(nameof(booking.SecondaryEndorserName), "College Dean name is required for Academic Requirements.");
                    if (string.IsNullOrWhiteSpace(booking.ApproverName))
                        ModelState.AddModelError(nameof(booking.ApproverName), "Vice President for Academic Affairs (VPAA) name is required.");
                    break;

                case NatureOfActivity.StudentOrgNonAcademic:
                    if (string.IsNullOrWhiteSpace(booking.EndorserOrAdviserName))
                        ModelState.AddModelError(nameof(booking.EndorserOrAdviserName), "Organization Adviser name is required for Student Organization activities.");
                    if (string.IsNullOrWhiteSpace(booking.SecondaryEndorserName))
                        ModelState.AddModelError(nameof(booking.SecondaryEndorserName), "OSS Director name is required for Student Organization activities.");
                    if (string.IsNullOrWhiteSpace(booking.ApproverName))
                        ModelState.AddModelError(nameof(booking.ApproverName), "Vice President for Student Affairs & Services (VPSAS) name is required.");
                    break;

                case NatureOfActivity.ResearchOrExtension:
                    if (string.IsNullOrWhiteSpace(booking.EndorserOrAdviserName))
                        ModelState.AddModelError(nameof(booking.EndorserOrAdviserName), "Office Director name is required for Research/Extension activities.");
                    if (string.IsNullOrWhiteSpace(booking.ApproverName))
                        ModelState.AddModelError(nameof(booking.ApproverName), "Vice President for Research, Extension & Development name is required.");
                    break;
            }
        }

        // Helper: Checks that an uploaded file exists, is .pdf, and is <= 10 MB
        private static string? ValidatePdfFile(IFormFile? file, string label)
        {
            const long maxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

            if (file == null || file.Length == 0)
                return $"Please attach the {label}.";

            if (!Path.GetExtension(file.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                return $"{label} must be a PDF (.pdf) file.";

            if (file.Length > maxFileSizeBytes)
                return $"{label} must be 10 MB or smaller.";

            return null;
        }

        // Helper: Saves a validated PDF to wwwroot/uploads/{subFolder} and returns its URL path
        private async Task<string> SavePdfFileAsync(IFormFile file, string subFolder)
        {
            string uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", subFolder);
            Directory.CreateDirectory(uploadsFolder);

            string uniqueFileName = $"{Guid.NewGuid()}.pdf";
            string physicalPath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(physicalPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/{subFolder}/{uniqueFileName}";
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
            if (!_bookingService.CanUserCancel(booking, DateTime.Now))
            {
                TempData["ErrorMessage"] = "Self-cancellation is only allowed at least 48 hours ...";
                return RedirectToAction(nameof(Index));
            }

            booking.Status = BookingStatus.Cancelled;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Booking cancelled successfully.";
            return RedirectToAction(nameof(Index));
        }

        // FAMO RETURN FOR RE-UPLOAD (Endorsed -> Pending): POST /Bookings/ReturnForReupload/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ReturnForReupload(int id, string? famoRemarks)
        {
            // 1. Find the booking
            var booking = await _context.Bookings
                .Include(b => b.UserAccount)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            // 2. Check the stage
            if (!_bookingService.CanReturnForReupload(booking))
            {
                TempData["ErrorMessage"] = "Only Endorsed bookings can be returned for re-upload.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 3. Require a remark
            string remarks = famoRemarks?.Trim() ?? string.Empty;
            if (remarks.Length == 0 || remarks.Length > 500)
            {
                TempData["ErrorMessage"] = "Please enter a remark (up to 500 characters) explaining what needs to be re-uploaded.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 4. Send it back to Pending and unlink the old PDFs
            booking.Status = BookingStatus.Pending;
            booking.FamoRemarks = remarks;
            booking.ApprovedEventRequestPdfPath = null;
            booking.EndorsementPdfPath = null;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            // 5. Notify the user
            _context.Notifications.Add(new Notification
            {
                UserAccountId = booking.UserAccountId,
                Title = "Documents Returned for Re-upload",
                Message = $"FAMO returned the documents for \"{booking.EventTitle}\". Open the booking to read the remarks, then upload both PDFs again.",
                LinkUrl = $"/Bookings/Details/{booking.Id}"
            });

            // 6. Save everything together
            await _context.SaveChangesAsync();

            // 7. Email the user too. A failed email does not undo the change
            string emailNote = await TrySendStatusEmailAsync(booking, "Returned") ? string.Empty : " (The email alert could not be sent.)";

            TempData["SuccessMessage"] = $"Booking #{booking.Id} was returned to the requester for re-upload.{emailNote}";
            return RedirectToAction(nameof(Details), new { id });
        }

        // FAMO ASSESS FEES (Endorsed -> Assessed): POST /Bookings/AssessFees/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AssessFees(
            int id,
            decimal? assessedVenueRentalFee,
            decimal? assessedEnergyFee,
            bool waiveVenueRental = false,
            bool waiveEnergyFee = false,
            string? famoRemarks = null)
        {
            // 1. Find the booking
            var booking = await _context.Bookings
                .Include(b => b.UserAccount)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            // 2. Check the stage
            if (!_bookingService.CanAssessFees(booking))
            {
                TempData["ErrorMessage"] = "Only Endorsed bookings can be assessed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 3. Check the input
            if (assessedEnergyFee == null && !waiveEnergyFee)
            {
                TempData["ErrorMessage"] = "Please enter the energy fee (0 if none) or mark it as waived.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // A blank venue fee means FAMO accepts the system's estimate
            decimal venueFee = assessedVenueRentalFee ?? booking.EstimatedVenueRentalFee;
            decimal energyFee = assessedEnergyFee ?? 0m;

            if (venueFee < 0 || venueFee > 1000000 || energyFee < 0 || energyFee > 1000000)
            {
                TempData["ErrorMessage"] = "Fees must be between ₱0 and ₱1,000,000.";
                return RedirectToAction(nameof(Details), new { id });
            }

            string? remarks = string.IsNullOrWhiteSpace(famoRemarks) ? null : famoRemarks.Trim();
            if (remarks?.Length > 500)
            {
                TempData["ErrorMessage"] = "FAMO remarks must be 500 characters or fewer.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 4. Save the assessment and move to Assessed
            _bookingService.ApplyFeeAssessment(booking, venueFee, energyFee, waiveVenueRental, waiveEnergyFee);
            booking.FamoRemarks = remarks;
            booking.Status = BookingStatus.Assessed;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            // 5. Notify the user of the amount to pay
            string paymentNote = booking.FinalTotalFee > 0
                ? $"Amount to pay: ₱{booking.FinalTotalFee:N2}. After paying, enter your Official Receipt number and date on the booking page."
                : "All fees are ₱0.00, so no payment is needed. Please wait for FAMO's final confirmation.";

            _context.Notifications.Add(new Notification
            {
                UserAccountId = booking.UserAccountId,
                Title = "Booking Fees Assessed",
                Message = $"FAMO assessed the fees for \"{booking.EventTitle}\". {paymentNote}",
                LinkUrl = $"/Bookings/Details/{booking.Id}"
            });

            // 6. Save everything together
            await _context.SaveChangesAsync();

            // 7. Email the user too. A failed email does not undo the change
            string emailNote = await TrySendStatusEmailAsync(booking, "Assessed") ? string.Empty : " (The email alert could not be sent.)";

            TempData["SuccessMessage"] = $"Booking #{booking.Id} assessed. Final total: ₱{booking.FinalTotalFee:N2}.{emailNote}";
            return RedirectToAction(nameof(Details), new { id });
        }

        // SUBMIT PAYMENT (Requester, status stays Assessed): POST /Bookings/SubmitPayment/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitPayment(
            int id,
            string? officialReceiptNumber,
            DateTime? officialReceiptDate)
        {
            // 1. Find the booking
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
            {
                return NotFound();
            }

            // 2. Only the booking owner can submit payment details
            string? userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int currentUserId) || booking.UserAccountId != currentUserId)
            {
                return Forbid();
            }

            // 3. Check the stage
            if (!_bookingService.CanSubmitPayment(booking))
            {
                TempData["ErrorMessage"] = "Payment details can only be submitted for an Assessed booking with an amount to pay.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 4. Check the input
            string receiptNumber = officialReceiptNumber?.Trim() ?? string.Empty;
            if (receiptNumber.Length == 0 || receiptNumber.Length > 50)
            {
                TempData["ErrorMessage"] = "Please enter the Official Receipt number (up to 50 characters).";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (officialReceiptDate == null || officialReceiptDate.Value.Date > DateTime.Today)
            {
                TempData["ErrorMessage"] = "Please enter a valid Official Receipt date that is not in the future.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 5. Save the receipt details. Status stays Assessed until FAMO verifies the payment
            booking.OfficialReceiptNumber = receiptNumber;
            booking.OfficialReceiptDate = officialReceiptDate.Value.Date;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            // 6. Notify all FAMO Admins
            var adminIds = await _context.UserAccounts
                .Where(u => u.Role == UserRole.Admin)
                .Select(u => u.Id)
                .ToListAsync();

            foreach (var adminId in adminIds)
            {
                _context.Notifications.Add(new Notification
                {
                    UserAccountId = adminId,
                    Title = "Payment Submitted for Verification",
                    Message = $"Booking #{booking.Id} (\"{booking.EventTitle}\") has O.R. No. {receiptNumber} dated {booking.OfficialReceiptDate:MMM dd, yyyy} for ₱{booking.FinalTotalFee:N2}. Please verify the payment.",
                    LinkUrl = $"/Bookings/Details/{booking.Id}"
                });
            }

            // 7. Save everything together
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Payment details submitted! FAMO will verify your Official Receipt.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // FAMO VERIFY PAYMENT (Assessed -> Paid): POST /Bookings/VerifyPayment/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> VerifyPayment(int id)
        {
            // 1. Find the booking
            var booking = await _context.Bookings
                .Include(b => b.UserAccount)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            // 2. Check the stage and that the O.R. details were entered
            if (!_bookingService.CanVerifyPayment(booking))
            {
                TempData["ErrorMessage"] = "Payment can only be verified for an Assessed booking with Official Receipt details.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 3. Move to Paid
            booking.Status = BookingStatus.Paid;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            // 4. Notify the user
            _context.Notifications.Add(new Notification
            {
                UserAccountId = booking.UserAccountId,
                Title = "Payment Verified",
                Message = $"FAMO verified your payment (O.R. No. {booking.OfficialReceiptNumber}) for \"{booking.EventTitle}\". Please wait for FAMO's final confirmation.",
                LinkUrl = $"/Bookings/Details/{booking.Id}"
            });

            // 5. Save everything together
            await _context.SaveChangesAsync();

            // 6. Email the user too. A failed email does not undo the change
            string emailNote = await TrySendStatusEmailAsync(booking, "Paid") ? string.Empty : " (The email alert could not be sent.)";

            TempData["SuccessMessage"] = $"Payment for Booking #{booking.Id} verified. It is now ready for final confirmation.{emailNote}";
            return RedirectToAction(nameof(Details), new { id });
        }

        // FAMO CONFIRM (Paid -> Confirmed, or Assessed -> Confirmed if the total is 0): POST /Bookings/Confirm/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Confirm(int id)
        {
            // 1. Find the booking
            var booking = await _context.Bookings
                .Include(b => b.UserAccount)
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                return NotFound();
            }

            // 2. Check the stage
            if (!_bookingService.CanConfirm(booking))
            {
                TempData["ErrorMessage"] = "Only Paid bookings, or Assessed bookings with no fees to pay, can be confirmed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 3. DOUBLE-BOOKING GUARDRAIL: stop if another Confirmed booking already overlaps
            if (await _bookingService.HasConfirmedOverlapAsync(booking))
            {
                TempData["ErrorMessage"] = $"Cannot confirm Booking #{booking.Id}: another confirmed booking already overlaps this venue and time slot.";
                return RedirectToAction(nameof(Details), new { id });
            }

            // 4. Confirm and notify the user
            booking.Status = BookingStatus.Confirmed;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            _context.Notifications.Add(new Notification
            {
                UserAccountId = booking.UserAccountId,
                Title = "Booking Confirmed",
                Message = $"Your booking for \"{booking.EventTitle}\" at {booking.Venue?.Name ?? "your chosen venue"} is confirmed. Final fee: ₱{booking.FinalTotalFee:N2}.",
                LinkUrl = $"/Bookings/Details/{booking.Id}"
            });

            // Save the winner FIRST so the free-slot calculator sees this time as booked
            await _context.SaveChangesAsync();

            // 5. Auto-reject every competing request and suggest alternatives
            var competingRequests = await _bookingService.GetCompetingRequestsAsync(booking);
            var autoRejectedWithRecs = new List<(Booking Competitor, string? RecommendationsSummary)>();

            foreach (var competitor in competingRequests)
            {
                string reason = $"Automatically declined because another overlapping request for {booking.Venue?.Name ?? "this venue"} was confirmed by FAMO.";
                if (!string.IsNullOrWhiteSpace(competitor.OfficialReceiptNumber))
                {
                    reason += " You already submitted payment details, so please contact FAMO about your payment.";
                }

                competitor.Status = BookingStatus.Rejected;
                competitor.FamoRemarks = reason;
                competitor.UpdatedAtUtc = DateTime.UtcNow;

                string? recSummary = await BuildRecommendationsSummaryAsync(competitor);
                autoRejectedWithRecs.Add((competitor, recSummary));

                string notifMessage = $"Your booking for \"{competitor.EventTitle}\" was declined. {reason}";
                if (!string.IsNullOrWhiteSpace(recSummary))
                {
                    notifMessage += $" — {recSummary}";
                }

                _context.Notifications.Add(new Notification
                {
                    UserAccountId = competitor.UserAccountId,
                    Title = "Booking Automatically Declined",
                    Message = LimitLength(notifMessage, 500),
                    LinkUrl = $"/Bookings/Details/{competitor.Id}"
                });
            }

            if (competingRequests.Count > 0)
            {
                await _context.SaveChangesAsync();
            }

            // 6. Email the confirmed user, and the declined users with their recommendations
            int failedEmails = 0;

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
                }
                catch
                {
                    failedEmails++;
                }
            }

            foreach (var (competitor, recSummary) in autoRejectedWithRecs)
            {
                if (competitor.UserAccount == null || competitor.Venue == null)
                {
                    continue;
                }

                try
                {
                    await _emailService.SendBookingStatusEmailAsync(
                        competitor.UserAccount.Email,
                        competitor.UserAccount.FullName,
                        competitor.EventTitle,
                        competitor.Venue.Name,
                        competitor.StartDateTime,
                        competitor.EndDateTime,
                        competitor.Status.ToString(),
                        null,
                        competitor.FamoRemarks,
                        recSummary);
                }
                catch
                {
                    failedEmails++;
                }
            }

            // 7. Tell FAMO exactly what happened in the status banner
            string competingNote = competingRequests.Count > 0
                ? $" {competingRequests.Count} overlapping request(s) were automatically rejected and notified."
                : string.Empty;

            if (failedEmails > 0)
            {
                TempData["WarningMessage"] = $"Booking #{booking.Id} confirmed.{competingNote} ({failedEmails} email alert(s) could not be sent.)";
            }
            else
            {
                TempData["SuccessMessage"] = $"Booking #{booking.Id} confirmed.{competingNote}";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // Helper: Emails the requester about a stage change. Returns false if the email could not be sent
        private async Task<bool> TrySendStatusEmailAsync(Booking booking, string statusLabel)
        {
            if (booking.UserAccount == null || booking.Venue == null)
            {
                return false;
            }

            try
            {
                await _emailService.SendBookingStatusEmailAsync(
                    booking.UserAccount.Email,
                    booking.UserAccount.FullName,
                    booking.EventTitle,
                    booking.Venue.Name,
                    booking.StartDateTime,
                    booking.EndDateTime,
                    statusLabel,
                    booking.FinalTotalFee,
                    booking.FamoRemarks);

                return true;
            }
            catch
            {
                return false;
            }
        }

        // Helper: Shortens text to fit a database column limit
        private static string LimitLength(string text, int maxLength)
        {
            return text.Length <= maxLength ? text : text[..(maxLength - 3)] + "...";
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

            if (!_bookingService.CanReject(booking))
            {
                TempData["ErrorMessage"] = "Only bookings that are not yet confirmed, rejected, or cancelled can be rejected.";
                return RedirectToAction(nameof(Details), new { id });
            }

            string remarks = famoRemarks?.Trim() ?? string.Empty;
            if (remarks.Length == 0 || remarks.Length > 500)
            {
                TempData["ErrorMessage"] = "Please enter FAMO remarks (up to 500 characters) explaining why this booking is being rejected.";
                return RedirectToAction(nameof(Details), new { id });
            }

            booking.Status = BookingStatus.Rejected;
            booking.FamoRemarks = remarks;
            booking.UpdatedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            string? recommendationsSummary = await BuildRecommendationsSummaryAsync(booking);

            string notifMessage = $"Your booking for \"{booking.EventTitle}\" at {booking.Venue?.Name ?? "your chosen venue"} was rejected. Remarks: {booking.FamoRemarks}";
            if (!string.IsNullOrWhiteSpace(recommendationsSummary))
            {
                notifMessage += $" — {recommendationsSummary}";
            }

            _context.Notifications.Add(new Notification
            {
                UserAccountId = booking.UserAccountId,
                Title = "Booking Rejected",
                Message = LimitLength(notifMessage, 500),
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
