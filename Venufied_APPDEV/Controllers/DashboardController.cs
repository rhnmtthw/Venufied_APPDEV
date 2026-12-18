using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Venufied_APPDEV.Services;

namespace Venufied_APPDEV.Controllers
{
    // FAMO-only summary page. All numbers come from IDashboardService; details live in Bookings
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        // GET /Dashboard
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var summary = await _dashboardService.GetSummaryAsync(DateTime.Now);
            return View(summary);
        }
    }
}
