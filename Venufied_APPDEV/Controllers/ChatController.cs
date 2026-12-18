using Venufied_APPDEV.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Services;

namespace Venufied_APPDEV.Controllers
{
    public class ChatAskRequest
    {
        public string Message { get; set; } = string.Empty;
    }

    public class ChatController : Controller
    {
        private const int HistoryDisplayLimit = 30;

        private readonly IChatService _chatService;
        private readonly ApplicationDbContext _context;

        public ChatController(IChatService chatService, ApplicationDbContext context)
        {
            _chatService = chatService;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> History(CancellationToken cancellationToken)
        {
            int? userId = GetCurrentUserId();
            if (userId == null)
            {
                return Json(new { messages = Array.Empty<object>() });
            }

            List<ChatMessage> recent = await _context.ChatMessages.AsNoTracking()
                .Where(c => c.UserAccountId == userId.Value)
                .OrderByDescending(c => c.Id)
                .Take(HistoryDisplayLimit)
                .ToListAsync(cancellationToken);

            recent.Reverse();

            return Json(new
            {
                messages = recent.Select(m => new
                {
                    role = m.Role == "user" ? "user" : "bot",
                    text = m.Content
                })
            });
        }

        [HttpPost]
        public async Task<IActionResult> Ask([FromBody] ChatAskRequest? request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
            {
                return Json(new
                {
                    reply = "Please type a question first so I can help you with PUP venues or schedules!"
                });
            }

            ChatAskResult result = await _chatService.AskAsync(GetCurrentUserId(), request.Message, cancellationToken);

            return Json(new
            {
                reply = result.Reply,
                draft = result.Draft
            });
        }

        [HttpPost]
        [Consumes("application/json")]
        public async Task<IActionResult> ConfirmBooking([FromBody] ChatBookingDraft? draft)
        {
            int? userId = GetCurrentUserId();
            if (userId == null)
            {
                return StatusCode(StatusCodes.Status401Unauthorized, new
                {
                    success = false,
                    errors = new[] { "Please log in before submitting a booking." }
                });
            }

            if (draft == null)
            {
                return BadRequest(new { success = false, errors = new[] { "No booking details were received." } });
            }

            BookingConfirmResult result = await _chatService.ConfirmBookingAsync(userId.Value, draft);

            if (!result.Success)
            {
                return BadRequest(new { success = false, errors = result.Errors });
            }

            return Json(new
            {
                success = true,
                bookingId = result.BookingId,
                warnings = result.Warnings
            });
        }

        private int? GetCurrentUserId()
        {
            string? claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out int id) ? id : null;
        }
    }
}
