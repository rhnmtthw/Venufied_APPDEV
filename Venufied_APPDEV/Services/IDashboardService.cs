using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    public interface IDashboardService
    {
        // All card numbers and the top-5 "By venue" rows for the FAMO dashboard
        Task<DashboardSummary> GetSummaryAsync(DateTime now);

        // Narrows a Bookings query to one dashboard queue, so each number and its list always match
        Task<IQueryable<Booking>> ApplyQueueAsync(IQueryable<Booking> query, BookingQueue queue, DateTime now);

        // Groups of active requests at the same venue whose times overlap (optionally one venue only)
        Task<List<BookingConflictGroup>> GetConflictGroupsAsync(int? venueId = null);

        // Workflow order used to group the Bookings list by stage
        IReadOnlyList<BookingStatus> GetStageOrder();

        // What users see for a status ("Pending" is shown as "Submitted")
        string GetStageLabel(BookingStatus status);

        string GetQueueLabel(BookingQueue queue);
    }
}
