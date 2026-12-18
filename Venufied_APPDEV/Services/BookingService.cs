using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;

        public BookingService(ApplicationDbContext context)
        {
            _context = context;
        }

        private const int CancellationCutoffHours = 48;

        public DateTime GetCancellationDeadline(Booking booking)
        {
            return booking.StartDateTime.AddHours(-CancellationCutoffHours);
        }

        public bool CanUserCancel(Booking booking, DateTime now)
        {
            if (booking.Status == BookingStatus.Cancelled || booking.Status == BookingStatus.Rejected)
            {
                return false;
            }

            return now < GetCancellationDeadline(booking);
        }

        // Once the signed PDFs are uploaded, the booking must keep matching the paper form
        public bool CanUserEdit(Booking booking)
        {
            return booking.Status == BookingStatus.Pending;
        }

        // Bookings with an Official Receipt are kept because they are payment records
        public bool CanUserDelete(Booking booking)
        {
            return (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Cancelled)
                && string.IsNullOrWhiteSpace(booking.OfficialReceiptNumber);
        }

        public bool CanReturnForReupload(Booking booking)
        {
            return booking.Status == BookingStatus.Endorsed;
        }

        public bool CanAssessFees(Booking booking)
        {
            return booking.Status == BookingStatus.Endorsed;
        }

        // Saves the assessed fees and waivers, then totals only the fees that were not waived
        public void ApplyFeeAssessment(
            Booking booking,
            decimal venueRentalFee,
            decimal energyFee,
            bool waiveVenueRental,
            bool waiveEnergyFee)
        {
            booking.AssessedVenueRentalFee = venueRentalFee;
            booking.AssessedEnergyFee = energyFee;
            booking.IsVenueRentalWaived = waiveVenueRental;
            booking.IsEnergyFeeWaived = waiveEnergyFee;

            decimal venueFeeToPay = waiveVenueRental ? 0m : venueRentalFee;
            decimal energyFeeToPay = waiveEnergyFee ? 0m : energyFee;

            booking.FinalTotalFee = venueFeeToPay + energyFeeToPay;
        }

        // Zero-fee bookings skip payment, so there must be an amount to pay
        public bool CanSubmitPayment(Booking booking)
        {
            return booking.Status == BookingStatus.Assessed && booking.FinalTotalFee > 0;
        }

        // Same stage as submitting a payment, but the O.R. details must already be entered
        public bool CanVerifyPayment(Booking booking)
        {
            return CanSubmitPayment(booking)
                && !string.IsNullOrWhiteSpace(booking.OfficialReceiptNumber)
                && booking.OfficialReceiptDate != null;
        }

        // Paid bookings can be confirmed. Zero-fee bookings skip Paid and go straight from Assessed
        public bool CanConfirm(Booking booking)
        {
            return booking.Status == BookingStatus.Paid
                || (booking.Status == BookingStatus.Assessed && booking.FinalTotalFee == 0);
        }

        // FAMO can reject at any stage before Confirmed
        public bool CanReject(Booking booking)
        {
            return booking.Status == BookingStatus.Pending
                || booking.Status == BookingStatus.Endorsed
                || booking.Status == BookingStatus.Assessed
                || booking.Status == BookingStatus.Paid;
        }

        // True if another Confirmed booking already holds this venue and time
        public async Task<bool> HasConfirmedOverlapAsync(Booking booking)
        {
            return await _context.Bookings.AnyAsync(b =>
                b.Id != booking.Id &&
                b.VenueId == booking.VenueId &&
                b.Status == BookingStatus.Confirmed &&
                b.StartDateTime < booking.EndDateTime &&
                b.EndDateTime > booking.StartDateTime);
        }

        // All unfinished requests for the same venue and an overlapping time
        public async Task<List<Booking>> GetCompetingRequestsAsync(Booking booking)
        {
            return await _context.Bookings
                .Include(b => b.UserAccount)
                .Include(b => b.Venue)
                .Where(b => b.Id != booking.Id
                            && b.VenueId == booking.VenueId
                            && (b.Status == BookingStatus.Pending
                                || b.Status == BookingStatus.Endorsed
                                || b.Status == BookingStatus.Assessed
                                || b.Status == BookingStatus.Paid)
                            && b.StartDateTime < booking.EndDateTime
                            && b.EndDateTime > booking.StartDateTime)
                .ToListAsync();
        }

        public (bool IsValid, decimal EstimatedFee, string? ErrorMessage) CalculateEstimatedVenueFee(
            Venue venue, DateTime start, DateTime end)
        {
            double totalHours = (end - start).TotalHours;

            if (totalHours <= 0)
            {
                return (false, 0, "End date and time must be after the start date and time.");
            }

            if (totalHours > 7)
            {
                return (false, 0, "PUP venue rentals are limited to a 4-hour initial block plus a maximum of 3 extension hours (7 hours total).");
            }

            // Night rentals start at 8:00 PM (20:00 in 24-hour time)
            bool isNightRental = start.Hour >= 20;

            decimal initialFee;
            decimal extensionRate;

            if (isNightRental)
            {
                if (venue.NightInitialFourHoursFee == null || venue.NightExtensionHourlyRate == null)
                {
                    return (false, 0, "This venue is not available for night rentals (8:00 PM - 12:00 MN).");
                }

                initialFee = venue.NightInitialFourHoursFee.Value;
                extensionRate = venue.NightExtensionHourlyRate.Value;
            }
            else
            {
                initialFee = venue.DayInitialFourHoursFee;
                extensionRate = venue.DayExtensionHourlyRate;
            }

            int extensionHours = 0;
            if (totalHours > 4)
            {
                extensionHours = (int)Math.Ceiling(totalHours - 4);
            }

            decimal estimatedFee = initialFee + (extensionHours * extensionRate);

            return (true, estimatedFee, null);
        }

        public async Task<(bool HasScheduleConflict, bool HasCapacityWarning, List<string> WarningMessages)> EvaluateBookingWarningsAsync(
            Venue venue, DateTime start, DateTime end, int expectedAttendees, int? ignoreBookingId = null)
        {
            var reasons = await BuildWarningReasonsAsync(venue, start, end, expectedAttendees, ignoreBookingId, false);

            bool hasScheduleConflict = reasons.Any(r => r.Kind == BookingWarningKind.ScheduleConflict);
            bool hasCapacityWarning = reasons.Any(r => r.Kind == BookingWarningKind.Capacity);

            return (hasScheduleConflict, hasCapacityWarning, reasons.Select(r => r.Message).ToList());
        }

        public async Task<List<BookingWarningReason>> GetWarningReasonsAsync(Booking booking, bool revealOtherBookings)
        {
            if (!booking.HasScheduleConflictWarning && !booking.HasCapacityWarning)
            {
                return new List<BookingWarningReason>();
            }

            var venue = booking.Venue ?? await _context.Venues.FindAsync(booking.VenueId);
            if (venue == null)
            {
                return new List<BookingWarningReason>();
            }

            return await BuildWarningReasonsAsync(
                venue, booking.StartDateTime, booking.EndDateTime, booking.ExpectedAttendees, booking.Id, revealOtherBookings);
        }

        private async Task<List<BookingWarningReason>> BuildWarningReasonsAsync(
            Venue venue, DateTime start, DateTime end, int expectedAttendees, int? ignoreBookingId, bool revealOtherBookings)
        {
            var reasons = new List<BookingWarningReason>();

            // Check active overlapping bookings (ignore Rejected and Cancelled)
            var overlappingBookings = await _context.Bookings
                .Where(b => b.VenueId == venue.Id
                    && (ignoreBookingId == null || b.Id != ignoreBookingId.Value)
                    && b.Status != BookingStatus.Rejected
                    && b.Status != BookingStatus.Cancelled
                    && b.StartDateTime < end
                    && b.EndDateTime > start)
                .ToListAsync();

            foreach (var booking in overlappingBookings)
            {
                string overlapped = revealOtherBookings
                    ? $"booking \"{booking.EventTitle}\" ({booking.Status})"
                    : booking.Status == BookingStatus.Confirmed
                        ? "a confirmed booking"
                        : "another request still in review";

                reasons.Add(new BookingWarningReason
                {
                    Kind = BookingWarningKind.ScheduleConflict,
                    Message = $"Schedule conflict: overlaps {overlapped} on {FormatTimeRange(booking.StartDateTime, booking.EndDateTime)}"
                });
            }

            var blockingEvents = await _context.CalendarEvents
                .Where(c => c.BlocksVenues
                    && (c.VenueId == null || c.VenueId == venue.Id)
                    && c.StartDateTime < end
                    && c.EndDateTime > start)
                .ToListAsync();

            foreach (var calendarEvent in blockingEvents)
            {
                string eventType = calendarEvent.EventType == CalendarEventType.Holiday ? "holiday" : "university event";

                reasons.Add(new BookingWarningReason
                {
                    Kind = BookingWarningKind.ScheduleConflict,
                    Message = $"Schedule conflict: overlaps {eventType} \"{calendarEvent.Title}\" on {FormatTimeRange(calendarEvent.StartDateTime, calendarEvent.EndDateTime)}"
                });
            }

            if (expectedAttendees > venue.Capacity)
            {
                reasons.Add(new BookingWarningReason
                {
                    Kind = BookingWarningKind.Capacity,
                    Message = $"Capacity: {expectedAttendees} expected attendees exceed the venue capacity of {venue.Capacity}"
                });
            }

            return reasons;
        }

        private static string FormatTimeRange(DateTime start, DateTime end)
        {
            return start.Date == end.Date
                ? $"{start:MMM d, yyyy h:mm tt} to {end:h:mm tt}"
                : $"{start:MMM d, yyyy h:mm tt} to {end:MMM d, yyyy h:mm tt}";
        }

        // 1. SAME VENUE, OTHER TIMES (Only Confirmed bookings & blocking events block slots)
        public async Task<List<FreeTimeSlot>> GetFreeSlotsAsync(int venueId, DateTime date)
        {
            DateTime dayStart = date.Date.AddHours(8);  // 8:00 AM
            DateTime dayEnd = date.Date.AddHours(17);   // 5:00 PM

            var blockingEvents = await _context.CalendarEvents
                .Where(c => c.BlocksVenues
                            && (c.VenueId == null || c.VenueId == venueId)
                            && c.StartDateTime < dayEnd
                            && c.EndDateTime > dayStart)
                .Select(c => new { c.StartDateTime, c.EndDateTime })
                .ToListAsync();

            var confirmedBookings = await _context.Bookings
                .Where(b => b.VenueId == venueId
                            && b.Status == BookingStatus.Confirmed
                            && b.StartDateTime < dayEnd
                            && b.EndDateTime > dayStart)
                .Select(b => new { b.StartDateTime, b.EndDateTime })
                .ToListAsync();

            var busyBlocks = blockingEvents
                .Concat(confirmedBookings)
                .Select(x => new
                {
                    Start = x.StartDateTime < dayStart ? dayStart : x.StartDateTime,
                    End = x.EndDateTime > dayEnd ? dayEnd : x.EndDateTime
                })
                .OrderBy(x => x.Start)
                .ToList();

            var freeSlots = new List<FreeTimeSlot>();
            DateTime cursor = dayStart;

            foreach (var block in busyBlocks)
            {
                if (block.Start > cursor && (block.Start - cursor).TotalMinutes >= 60)
                {
                    freeSlots.Add(new FreeTimeSlot { Start = cursor, End = block.Start });
                }

                if (block.End > cursor)
                {
                    cursor = block.End;
                }
            }

            if (dayEnd > cursor && (dayEnd - cursor).TotalMinutes >= 60)
            {
                freeSlots.Add(new FreeTimeSlot { Start = cursor, End = dayEnd });
            }

            return freeSlots;
        }

        // 2. OTHER VENUES, SAME TIME (Only Confirmed bookings & blocking events block slots)
        public async Task<List<AlternativeVenueRecommendation>> GetAlternativeVenuesAsync(
            DateTime start,
            DateTime end,
            int expectedAttendees,
            int? excludeVenueId = null)
        {
            if (end <= start)
            {
                return new List<AlternativeVenueRecommendation>();
            }

            bool hasCampusWideBlock = await _context.CalendarEvents
                .AnyAsync(c => c.BlocksVenues
                               && c.VenueId == null
                               && c.StartDateTime < end
                               && c.EndDateTime > start);

            if (hasCampusWideBlock)
            {
                return new List<AlternativeVenueRecommendation>();
            }

            var bookedVenueIds = await _context.Bookings
                .Where(b => b.Status == BookingStatus.Confirmed
                            && b.StartDateTime < end
                            && b.EndDateTime > start)
                .Select(b => b.VenueId)
                .Distinct()
                .ToListAsync();

            var blockedVenueIds = await _context.CalendarEvents
                .Where(c => c.BlocksVenues
                            && c.VenueId != null
                            && c.StartDateTime < end
                            && c.EndDateTime > start)
                .Select(c => c.VenueId!.Value)
                .Distinct()
                .ToListAsync();

            var unavailableIds = bookedVenueIds.Concat(blockedVenueIds).ToHashSet();

            var candidateVenues = await _context.Venues
                .Where(v => v.IsRentable
                            && v.Capacity >= expectedAttendees
                            && (excludeVenueId == null || v.Id != excludeVenueId.Value)
                            && !unavailableIds.Contains(v.Id))
                .ToListAsync();

            var recommendations = new List<AlternativeVenueRecommendation>();

            foreach (var venue in candidateVenues)
            {
                var feeResult = CalculateEstimatedVenueFee(venue, start, end);
                if (!feeResult.IsValid)
                {
                    continue;
                }

                recommendations.Add(new AlternativeVenueRecommendation
                {
                    VenueId = venue.Id,
                    VenueName = venue.Name,
                    Category = venue.Category,
                    Location = venue.Location,
                    Capacity = venue.Capacity,
                    Amenity = venue.Amenity,
                    EstimatedFee = feeResult.EstimatedFee
                });
            }

            return recommendations
                .OrderBy(r => r.Capacity - expectedAttendees)
                .ThenBy(r => r.EstimatedFee)
                .ThenBy(r => r.VenueName)
                .ToList();
        }

        public async Task<BookingConflictCheckResult> CheckConflictAndRecommendationsAsync(
            int venueId,
            DateTime start,
            DateTime end,
            int expectedAttendees)
        {
            var result = new BookingConflictCheckResult();

            if (end <= start)
            {
                return result;
            }

            result.HasBlockingCalendarEvent = await _context.CalendarEvents
                .AnyAsync(c => c.BlocksVenues
                               && (c.VenueId == null || c.VenueId == venueId)
                               && c.StartDateTime < end
                               && c.EndDateTime > start);

            result.HasApprovedConflict = await _context.Bookings
                .AnyAsync(b => b.VenueId == venueId
                               && b.Status == BookingStatus.Confirmed
                               && b.StartDateTime < end
                               && b.EndDateTime > start);

            result.HasPendingConflict = await _context.Bookings
                .AnyAsync(b => b.VenueId == venueId
                               && (b.Status == BookingStatus.Pending
                                   || b.Status == BookingStatus.Endorsed
                                   || b.Status == BookingStatus.Assessed
                                   || b.Status == BookingStatus.Paid)
                               && b.StartDateTime < end
                               && b.EndDateTime > start);

            if (result.HasBlockingCalendarEvent)
            {
                result.ConflictMessage = "This venue is blocked by a PUP holiday or university event during this time.";
            }
            else if (result.HasApprovedConflict)
            {
                result.ConflictMessage = "This time slot is already booked.";
            }
            else if (result.HasPendingConflict)
            {
                result.ConflictMessage = "Another request for this slot is waiting for FAMO approval. You can still submit as a backup or pick an alternative below.";
            }

            if (result.HasAnyConflict)
            {
                result.SameVenueFreeSlots = await GetFreeSlotsAsync(venueId, start.Date);
                result.AlternativeVenues = await GetAlternativeVenuesAsync(start, end, expectedAttendees, excludeVenueId: venueId);
            }

            return result;
        }

        public List<(string Field, string Message)> GetRequiredEndorserErrors(Booking booking)
        {
            var errors = new List<(string Field, string Message)>();

            switch (booking.NatureOfActivity)
            {
                case NatureOfActivity.AdministrativeOffice:
                    if (string.IsNullOrWhiteSpace(booking.EndorserOrAdviserName))
                        errors.Add((nameof(booking.EndorserOrAdviserName), "Office Director name is required for Administrative Office activities."));
                    if (string.IsNullOrWhiteSpace(booking.ApproverName))
                        errors.Add((nameof(booking.ApproverName), "Concerned Vice President name is required."));
                    break;

                case NatureOfActivity.AcademicRequirement:
                    if (string.IsNullOrWhiteSpace(booking.EndorserOrAdviserName))
                        errors.Add((nameof(booking.EndorserOrAdviserName), "Department Chairperson name is required for Academic Requirements."));
                    if (string.IsNullOrWhiteSpace(booking.SecondaryEndorserName))
                        errors.Add((nameof(booking.SecondaryEndorserName), "College Dean name is required for Academic Requirements."));
                    if (string.IsNullOrWhiteSpace(booking.ApproverName))
                        errors.Add((nameof(booking.ApproverName), "Vice President for Academic Affairs (VPAA) name is required."));
                    break;

                case NatureOfActivity.StudentOrgNonAcademic:
                    if (string.IsNullOrWhiteSpace(booking.EndorserOrAdviserName))
                        errors.Add((nameof(booking.EndorserOrAdviserName), "Organization Adviser name is required for Student Organization activities."));
                    if (string.IsNullOrWhiteSpace(booking.SecondaryEndorserName))
                        errors.Add((nameof(booking.SecondaryEndorserName), "OSS Director name is required for Student Organization activities."));
                    if (string.IsNullOrWhiteSpace(booking.ApproverName))
                        errors.Add((nameof(booking.ApproverName), "Vice President for Student Affairs & Services (VPSAS) name is required."));
                    break;

                case NatureOfActivity.ResearchOrExtension:
                    if (string.IsNullOrWhiteSpace(booking.EndorserOrAdviserName))
                        errors.Add((nameof(booking.EndorserOrAdviserName), "Office Director name is required for Research/Extension activities."));
                    if (string.IsNullOrWhiteSpace(booking.ApproverName))
                        errors.Add((nameof(booking.ApproverName), "Vice President for Research, Extension & Development name is required."));
                    break;
            }

            return errors;
        }

        public async Task<BookingValidationResult> ValidateNewBookingAsync(Booking booking)
        {
            var result = new BookingValidationResult();

            var annotationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
            var validationContext = new System.ComponentModel.DataAnnotations.ValidationContext(booking);
            if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
                    booking, validationContext, annotationResults, validateAllProperties: true))
            {
                foreach (var item in annotationResults)
                {
                    string field = item.MemberNames.FirstOrDefault() ?? string.Empty;
                    result.Errors.Add((field, item.ErrorMessage ?? "Invalid value."));
                }
            }

            result.Errors.AddRange(GetRequiredEndorserErrors(booking));

            var venue = await _context.Venues
                .AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == booking.VenueId && v.IsRentable);

            if (venue == null)
            {
                result.Errors.Add((nameof(booking.VenueId), "Please select a valid, rentable PUP venue."));
                return result;
            }

            result.Venue = venue;

            var feeResult = CalculateEstimatedVenueFee(venue, booking.StartDateTime, booking.EndDateTime);
            if (!feeResult.IsValid)
            {
                result.Errors.Add((nameof(booking.EndDateTime), feeResult.ErrorMessage ?? "Invalid booking time."));
            }
            else
            {
                result.EstimatedFee = feeResult.EstimatedFee;
            }

            return result;
        }
    }
}
