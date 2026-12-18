using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly ApplicationDbContext _context;
        private readonly IBookingService _bookingService;

        public DashboardService(ApplicationDbContext context, IBookingService bookingService)
        {
            _context = context;
            _bookingService = bookingService;
        }

        private const int TopVenueCount = 5;

        // "Active" = still in the workflow and competing for the slot (same set as GetCompetingRequestsAsync)
        private static readonly BookingStatus[] ActiveStatuses =
        {
            BookingStatus.Pending,
            BookingStatus.Endorsed,
            BookingStatus.Assessed,
            BookingStatus.Paid
        };

        private static readonly BookingStatus[] StageOrder =
        {
            BookingStatus.Pending,
            BookingStatus.Endorsed,
            BookingStatus.Assessed,
            BookingStatus.Paid,
            BookingStatus.Confirmed,
            BookingStatus.Rejected,
            BookingStatus.Cancelled
        };

        public IReadOnlyList<BookingStatus> GetStageOrder() => StageOrder;

        public string GetStageLabel(BookingStatus status)
        {
            return status == BookingStatus.Pending ? "Submitted" : status.ToString();
        }

        public string GetQueueLabel(BookingQueue queue)
        {
            return queue switch
            {
                BookingQueue.ToAssess => "To assess",
                BookingQueue.ToVerifyPayment => "To verify payment",
                BookingQueue.ToConfirm => "To confirm",
                BookingQueue.Conflicts => "In a conflict",
                BookingQueue.Active => "Active requests",
                BookingQueue.ConfirmedThisWeek => "Confirmed events this week",
                BookingQueue.FeesThisMonth => "Confirmed bookings this month (fees)",
                _ => queue.ToString()
            };
        }

        // Monday 00:00 of the current week
        private static DateTime GetWeekStart(DateTime now)
        {
            int daysSinceMonday = ((int)now.DayOfWeek + 6) % 7;
            return now.Date.AddDays(-daysSinceMonday);
        }

        private static DateTime GetMonthStart(DateTime now)
        {
            return new DateTime(now.Year, now.Month, 1);
        }

        public async Task<IQueryable<Booking>> ApplyQueueAsync(IQueryable<Booking> query, BookingQueue queue, DateTime now)
        {
            DateTime weekStart = GetWeekStart(now);
            DateTime weekEnd = weekStart.AddDays(7);
            DateTime monthStart = GetMonthStart(now);
            DateTime monthEnd = monthStart.AddMonths(1);

            switch (queue)
            {
                case BookingQueue.ToAssess:
                    // Same rule as IBookingService.CanAssessFees
                    return query.Where(b => b.Status == BookingStatus.Endorsed);

                case BookingQueue.ToVerifyPayment:
                    // Same rule as IBookingService.CanVerifyPayment: Assessed, has a fee, O.R. entered
                    return query.Where(b => b.Status == BookingStatus.Assessed
                                            && b.FinalTotalFee > 0
                                            && b.OfficialReceiptNumber != null
                                            && b.OfficialReceiptNumber != ""
                                            && b.OfficialReceiptDate != null);

                case BookingQueue.ToConfirm:
                    // Same rule as IBookingService.CanConfirm: Paid, or Assessed with nothing to pay
                    return query.Where(b => b.Status == BookingStatus.Paid
                                            || (b.Status == BookingStatus.Assessed && b.FinalTotalFee == 0));

                case BookingQueue.Active:
                    return query.Where(b => ActiveStatuses.Contains(b.Status));

                case BookingQueue.Conflicts:
                    var groups = await GetConflictGroupsAsync();
                    var conflictIds = groups
                        .SelectMany(g => g.Entries)
                        .Select(e => e.Booking.Id)
                        .ToList();
                    return query.Where(b => conflictIds.Contains(b.Id));

                case BookingQueue.ConfirmedThisWeek:
                    return query.Where(b => b.Status == BookingStatus.Confirmed
                                            && b.StartDateTime >= weekStart
                                            && b.StartDateTime < weekEnd);

                case BookingQueue.FeesThisMonth:
                    // Counted by event date: confirmed events happening this month
                    return query.Where(b => b.Status == BookingStatus.Confirmed
                                            && b.StartDateTime >= monthStart
                                            && b.StartDateTime < monthEnd);

                default:
                    return query;
            }
        }

        public async Task<DashboardSummary> GetSummaryAsync(DateTime now)
        {
            var bookings = _context.Bookings.AsQueryable();

            var summary = new DashboardSummary
            {
                WeekStart = GetWeekStart(now),
                MonthStart = GetMonthStart(now)
            };

            summary.ToAssessCount = await (await ApplyQueueAsync(bookings, BookingQueue.ToAssess, now)).CountAsync();
            summary.ToVerifyPaymentCount = await (await ApplyQueueAsync(bookings, BookingQueue.ToVerifyPayment, now)).CountAsync();
            summary.ToConfirmCount = await (await ApplyQueueAsync(bookings, BookingQueue.ToConfirm, now)).CountAsync();
            summary.ConfirmedThisWeekCount = await (await ApplyQueueAsync(bookings, BookingQueue.ConfirmedThisWeek, now)).CountAsync();
            summary.FeesThisMonth = await (await ApplyQueueAsync(bookings, BookingQueue.FeesThisMonth, now))
                .SumAsync(b => b.FinalTotalFee ?? 0m);

            var conflictGroups = await GetConflictGroupsAsync();
            summary.ConflictSlotCount = conflictGroups.Count;

            var conflictsByVenue = conflictGroups
                .GroupBy(g => g.VenueId)
                .ToDictionary(g => g.Key, g => g.Count());

            // Only venues that have active bookings
            var activeByVenue = await (await ApplyQueueAsync(bookings, BookingQueue.Active, now))
                .GroupBy(b => new { b.VenueId, VenueName = b.Venue!.Name })
                .Select(g => new { g.Key.VenueId, g.Key.VenueName, ActiveCount = g.Count() })
                .ToListAsync();

            // Conflicts first, then most active, top 5
            summary.TopVenues = activeByVenue
                .Select(v => new VenueActivityRow
                {
                    VenueId = v.VenueId,
                    VenueName = v.VenueName,
                    ActiveCount = v.ActiveCount,
                    ConflictSlotCount = conflictsByVenue.GetValueOrDefault(v.VenueId)
                })
                .OrderByDescending(v => v.ConflictSlotCount)
                .ThenByDescending(v => v.ActiveCount)
                .ThenBy(v => v.VenueName)
                .Take(TopVenueCount)
                .ToList();

            return summary;
        }

        public async Task<List<BookingConflictGroup>> GetConflictGroupsAsync(int? venueId = null)
        {
            var activeBookings = await _context.Bookings
                .Include(b => b.Venue)
                .Include(b => b.UserAccount)
                .Where(b => ActiveStatuses.Contains(b.Status)
                            && (venueId == null || b.VenueId == venueId.Value))
                .ToListAsync();

            var groups = new List<BookingConflictGroup>();

            foreach (var venueBookings in activeBookings.GroupBy(b => b.VenueId))
            {
                // Sweep by start time: a booking joins the current group if it starts
                // before the group's latest end time (so A-B and B-C overlaps form one group)
                var current = new List<Booking>();
                DateTime currentEnd = DateTime.MinValue;

                foreach (var booking in venueBookings.OrderBy(b => b.StartDateTime))
                {
                    if (current.Count > 0 && booking.StartDateTime >= currentEnd)
                    {
                        AddGroupIfConflict(groups, current);
                        current = new List<Booking>();
                    }

                    current.Add(booking);
                    if (booking.EndDateTime > currentEnd)
                    {
                        currentEnd = booking.EndDateTime;
                    }
                }

                AddGroupIfConflict(groups, current);
            }

            return groups
                .OrderBy(g => g.Start)
                .ThenBy(g => g.VenueName)
                .ToList();
        }

        private void AddGroupIfConflict(List<BookingConflictGroup> groups, List<Booking> bookings)
        {
            // One booking alone is not a conflict
            if (bookings.Count < 2)
            {
                return;
            }

            // Most progressed first, then earliest submitted
            var ordered = bookings
                .OrderByDescending(GetProgressRank)
                .ThenBy(b => b.CreatedAtUtc)
                .ToList();

            var venue = ordered[0].Venue;

            groups.Add(new BookingConflictGroup
            {
                VenueId = ordered[0].VenueId,
                VenueName = venue?.Name ?? string.Empty,
                VenueCapacity = venue?.Capacity ?? 0,
                Start = bookings.Min(b => b.StartDateTime),
                End = bookings.Max(b => b.EndDateTime),
                Entries = ordered
                    .Select((b, index) => new BookingConflictEntry
                    {
                        Booking = b,
                        IsFirstInLine = index == 0
                    })
                    .ToList()
            });
        }

        // How far a request is in the workflow. Reuses the BookingService rules so the order stays in sync
        private int GetProgressRank(Booking booking)
        {
            if (_bookingService.CanConfirm(booking))
            {
                return 5; // Paid, or Assessed with nothing to pay
            }

            if (_bookingService.CanVerifyPayment(booking))
            {
                return 4; // Assessed and O.R. entered
            }

            return booking.Status switch
            {
                BookingStatus.Assessed => 3,
                BookingStatus.Endorsed => 2,
                BookingStatus.Pending => 1,
                _ => 0
            };
        }
    }
}
