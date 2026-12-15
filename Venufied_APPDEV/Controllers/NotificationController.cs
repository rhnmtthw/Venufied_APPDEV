using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;

namespace Venufied_APPDEV.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NotificationsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Helper: reads the logged-in user's ID from their cookie
        private int? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(userIdClaim, out int userId) ? userId : null;
        }

        // GET /Notifications/GetLatest
        [HttpGet]
        public async Task<IActionResult> GetLatest()
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized();
            }

            var unreadCount = await _context.Notifications
                .CountAsync(n => n.UserAccountId == currentUserId.Value && !n.IsRead);

            var items = await _context.Notifications
                .Where(n => n.UserAccountId == currentUserId.Value)
                .OrderByDescending(n => n.CreatedAtUtc)
                .Take(10)
                .Select(n => new
                {
                    id = n.Id,
                    title = n.Title,
                    message = n.Message,
                    linkUrl = n.LinkUrl,
                    isRead = n.IsRead,
                    createdAtUtc = n.CreatedAtUtc
                })
                .ToListAsync();

            return Json(new { unreadCount, items });
        }

        // POST /Notifications/MarkAsRead?id=5
        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized();
            }

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.UserAccountId == currentUserId.Value);

            if (notification == null)
            {
                return NotFound();
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return Ok(new { success = true });
        }

        // POST /Notifications/MarkAllAsRead
        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var currentUserId = GetCurrentUserId();
            if (currentUserId == null)
            {
                return Unauthorized();
            }

            var unreadNotifications = await _context.Notifications
                .Where(n => n.UserAccountId == currentUserId.Value && !n.IsRead)
                .ToListAsync();

            foreach (var notification in unreadNotifications)
            {
                notification.IsRead = true;
            }

            if (unreadNotifications.Count > 0)
            {
                await _context.SaveChangesAsync();
            }

            return Ok(new { success = true });
        }
    }
}