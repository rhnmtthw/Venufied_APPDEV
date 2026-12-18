using Venufied_APPDEV.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Venufied_APPDEV.Services;

namespace Venufied_APPDEV.Controllers
{
    public class ChatAskRequest
    {
        public string Message { get; set; } = string.Empty;
    }

    public class ChatController : Controller
    {
        private readonly IChatService _chatService;

        public ChatController(IChatService chatService)
        {
            _chatService = chatService;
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
