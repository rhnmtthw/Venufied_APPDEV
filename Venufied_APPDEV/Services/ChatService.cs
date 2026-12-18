using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    public interface IChatService
    {
        Task<ChatAskResult> AskAsync(int? userId, string message, CancellationToken cancellationToken = default);

        Task<BookingConfirmResult> ConfirmBookingAsync(int userId, ChatBookingDraft draft);
    }

    public class ChatService : IChatService
    {
        private const string FallbackModel = "gemini-2.5-flash-lite";
        private const int HistoryMessageLimit = 12;
        private const int MaxToolRounds = 4;

        private readonly ApplicationDbContext _context;
        private readonly IBookingService _bookingService;
        private readonly IChatToolService _toolService;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ChatService> _logger;

        public ChatService(
            ApplicationDbContext context,
            IBookingService bookingService,
            IChatToolService toolService,
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory,
            ILogger<ChatService> logger)
        {
            _context = context;
            _bookingService = bookingService;
            _toolService = toolService;
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<ChatAskResult> AskAsync(int? userId, string message, CancellationToken cancellationToken = default)
        {
            string? apiKey = _configuration["GeminiSettings:ApiKey"];
            string model = _configuration["GeminiSettings:Model"] ?? "gemini-3.5-flash-lite";

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return Reply("The AI assistant is currently in offline mode because no Gemini API key is configured yet.");
            }

            try
            {
                UserAccount? user = userId == null
                    ? null
                    : await _context.UserAccounts.AsNoTracking()
                        .FirstOrDefaultAsync(u => u.Id == userId.Value, cancellationToken);

                string snapshot = await BuildLiveCampusSnapshotAsync();
                string systemPrompt = BuildSystemInstruction(snapshot, user);

                var contents = new List<object>();
                if (user != null)
                {
                    contents.AddRange(await LoadHistoryAsync(user.Id, cancellationToken));
                }
                contents.Add(new { role = "user", parts = new[] { new { text = message.Trim() } } });

                object? tools = user == null
                    ? null
                    : new[] { new { functionDeclarations = _toolService.GetFunctionDeclarations() } };

                ChatBookingDraft? draft = null;
                string replyText = string.Empty;

                for (int round = 0; round <= MaxToolRounds; round++)
                {
                    JsonNode? response = await CallGeminiAsync(apiKey, model, systemPrompt, contents, tools, cancellationToken);
                    if (response == null)
                    {
                        return Reply("Gemini is experiencing high traffic right now. Please wait a few seconds and ask again!");
                    }

                    JsonNode? modelContent = response["candidates"]?[0]?["content"];
                    JsonArray? parts = modelContent?["parts"] as JsonArray;

                    var functionCalls = parts?
                        .Where(p => p?["functionCall"] != null)
                        .ToList() ?? new List<JsonNode?>();

                    if (user == null || functionCalls.Count == 0)
                    {
                        replyText = ExtractText(parts);
                        break;
                    }

                    contents.Add(JsonNode.Parse(modelContent!.ToJsonString())!);

                    var responseParts = new List<object>();
                    foreach (var part in functionCalls)
                    {
                        string toolName = part!["functionCall"]?["name"]?.GetValue<string>() ?? string.Empty;
                        JsonObject args = part["functionCall"]?["args"] as JsonObject ?? new JsonObject();

                        ChatToolResult toolResult = await _toolService.ExecuteAsync(toolName, args, user.Id);
                        if (toolResult.Draft != null)
                        {
                            draft = toolResult.Draft;
                        }

                        responseParts.Add(new
                        {
                            functionResponse = new { name = toolName, response = new { result = toolResult.Payload } }
                        });
                    }

                    contents.Add(new { role = "user", parts = responseParts });
                }

                if (string.IsNullOrWhiteSpace(replyText))
                {
                    replyText = "I couldn't generate a response for that. Please try rephrasing your question.";
                }

                if (user != null)
                {
                    _context.ChatMessages.Add(new ChatMessage { UserAccountId = user.Id, Role = "user", Content = message.Trim() });
                    _context.ChatMessages.Add(new ChatMessage { UserAccountId = user.Id, Role = "model", Content = replyText });
                    await _context.SaveChangesAsync(cancellationToken);
                }

                return new ChatAskResult { Reply = replyText, Draft = draft };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AI assistant request failed.");
                return Reply("The AI assistant is temporarily unavailable. You can still browse /Venues or /CalendarEvents directly!");
            }
        }

        public async Task<BookingConfirmResult> ConfirmBookingAsync(int userId, ChatBookingDraft draft)
        {
            Booking booking = draft.ToBooking(userId);
            var validation = await _bookingService.ValidateNewBookingAsync(booking);
            if (!validation.IsValid)
            {
                return new BookingConfirmResult
                {
                    Success = false,
                    Errors = validation.Errors.Select(e => e.Message).ToList()
                };
            }

            Venue venue = validation.Venue!;
            booking.EstimatedVenueRentalFee = validation.EstimatedFee;
            booking.FinalTotalFee = null;
            booking.Status = BookingStatus.Pending;
            booking.CreatedAtUtc = DateTime.UtcNow;

            var warnings = await _bookingService.EvaluateBookingWarningsAsync(
                venue, booking.StartDateTime, booking.EndDateTime, booking.ExpectedAttendees);
            booking.HasScheduleConflictWarning = warnings.HasScheduleConflict;
            booking.HasCapacityWarning = warnings.HasCapacityWarning;

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            var adminIds = await _context.UserAccounts
                .Where(u => u.Role == UserRole.Admin)
                .Select(u => u.Id)
                .ToListAsync();

            foreach (int adminId in adminIds)
            {
                _context.Notifications.Add(new Notification
                {
                    UserAccountId = adminId,
                    Title = "New Booking Request",
                    Message = $"{booking.RequestingPartyOrOrg} requested {venue.Name} for \"{booking.EventTitle}\" on {booking.StartDateTime:MMM dd, yyyy}.",
                    LinkUrl = $"/Bookings/Details/{booking.Id}"
                });
            }

            if (adminIds.Count > 0)
            {
                await _context.SaveChangesAsync();
            }

            return new BookingConfirmResult
            {
                Success = true,
                BookingId = booking.Id,
                Warnings = warnings.WarningMessages
            };
        }

        private async Task<JsonNode?> CallGeminiAsync(
            string apiKey,
            string model,
            string systemPrompt,
            List<object> contents,
            object? tools,
            CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient("Gemini");

            string[] modelsToTry = new[] { model, FallbackModel }
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            foreach (string currentModel in modelsToTry)
            {
                object generationConfig = currentModel.StartsWith("gemini-3", StringComparison.OrdinalIgnoreCase)
                    ? new { maxOutputTokens = 2048, thinkingConfig = new { thinkingLevel = "MINIMAL" } }
                    : new { maxOutputTokens = 2048 };

                var payload = new Dictionary<string, object?>
                {
                    ["system_instruction"] = new { parts = new[] { new { text = systemPrompt } } },
                    ["contents"] = contents,
                    ["generationConfig"] = generationConfig
                };
                if (tools != null)
                {
                    payload["tools"] = tools;
                }

                string endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{currentModel}:generateContent";

                using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
                httpRequest.Headers.Add("x-goog-api-key", apiKey);
                httpRequest.Content = new StringContent(
                    JsonSerializer.Serialize(payload),
                    Encoding.UTF8,
                    "application/json");

                using var httpResponse = await client.SendAsync(httpRequest, cancellationToken);
                string body = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

                if (httpResponse.IsSuccessStatusCode)
                {
                    return JsonNode.Parse(body);
                }

                int statusCode = (int)httpResponse.StatusCode;
                if (statusCode == 503 || statusCode == 429)
                {
                    continue;
                }

                break;
            }

            return null;
        }

        private static string ExtractText(JsonArray? parts)
        {
            var builder = new StringBuilder();
            if (parts == null) return string.Empty;

            foreach (var part in parts)
            {
                if (part?["thought"]?.GetValue<bool>() == true) continue;

                string? text = part?["text"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(text)) builder.Append(text);
            }

            return builder.ToString().Trim();
        }

        private async Task<List<object>> LoadHistoryAsync(int userId, CancellationToken cancellationToken)
        {
            var recent = await _context.ChatMessages.AsNoTracking()
                .Where(c => c.UserAccountId == userId)
                .OrderByDescending(c => c.Id)
                .Take(HistoryMessageLimit)
                .ToListAsync(cancellationToken);

            recent.Reverse();

            int start = recent.FindIndex(m => m.Role == "user");
            if (start < 0) return new List<object>();

            return recent.Skip(start)
                .Select(m => (object)new { role = m.Role, parts = new[] { new { text = m.Content } } })
                .ToList();
        }

        private static ChatAskResult Reply(string text) => new() { Reply = text };

        private static string BuildSystemInstruction(string liveSnapshot, UserAccount? user)
        {
            string who = user == null
                ? "The visitor is NOT logged in. Give general campus information only. Do not look up or discuss personal bookings, and tell them to log in to book or check their requests."
                : $"You are helping {user.FullName} (role: {user.Role}, organization/position: {user.OrgOrPosition ?? "not given"}, department/office: {user.DepartmentOrOffice ?? "not given"}). Tailor your answers to this person. Use your tools to check only this person's own bookings and to prepare bookings for them.";

            return $"""
                You are the official AI Assistant for Venufied, the PUP Venue Reservation and Scheduling System managed by FAMO (Facilities Management Office).

                WHO YOU ARE TALKING TO:
                {who}

                OFFICIAL PUP 2025 BOR RENTAL MATRIX RULES:
                - Standard rental is a 4-hour initial block (often PHP 0.00 / free for PUP daytime bookings, depending on the venue).
                - Maximum extension is 3 extra hours (7 hours total maximum per booking).
                - Daytime window: 8:00 AM to 5:00 PM.
                - Nighttime window: 8:00 PM to 12:00 MN (only available for venues that have Night rates).
                - Only venues marked "Rentable" can be reserved.
                - BOOKING STAGES: Pending (shown to users as "Submitted"), Endorsed, Assessed, and Paid are requests still in progress. Only Confirmed reserves the slot.

                TOOLS:
                - check_venue_availability, estimate_venue_fee: use these for any date or time, including dates beyond the live snapshot. Never guess availability.
                - list_my_bookings, get_my_booking_status: only for the logged-in user's own bookings.
                - prepare_booking_draft: prepares a booking for the user to review.

                BOOKING RULES:
                - You can NEVER save a booking yourself. You only prepare a draft. The user must press the Confirm button in the chat to submit it.
                - To book, collect: venue, start and end time, expected attendees, nature of activity (1 Administrative Office, 2 Subject / Academic Requirement, 3 Student Org Non-Academic Activity, 4 Research / Extension Activity), event title, purpose, and contact number.
                - Ask for the endorser and approver names the activity type needs: Administrative Office needs an office director and a concerned vice president; Academic Requirement needs a department chairperson, a college dean, and the VPAA; Student Org needs an adviser, an OSS director, and the VPSAS; Research/Extension needs an office director and the VP for Research, Extension & Development.
                - When prepare_booking_draft reports problems, ask the user for those details.
                - When a draft is ready, summarize it in a few plain sentences and say it is NOT saved yet until they press Confirm.
                - The LIVE CAMPUS SNAPSHOT only covers the window shown below. Use check_venue_availability for anything outside it.

                STYLE:
                - Use plain text only. Do NOT use Markdown symbols like ** or *. Use a dash (-) or bullet (â€¢) for lists, with each list item on its own line.
                - Keep answers concise, friendly, and clear (2-4 short sentences or a brief bullet list).

                LIVE CAMPUS SNAPSHOT:
                {liveSnapshot}
                """;
        }

        private async Task<string> BuildLiveCampusSnapshotAsync()
        {
            DateTime now = DateTime.Now;
            DateTime thirtyDaysFromNow = now.AddDays(30);

            var venues = await _context.Venues
                .AsNoTracking()
                .OrderBy(v => v.Name)
                .ToListAsync();

            var upcomingEvents = await _context.CalendarEvents
                .AsNoTracking()
                .Include(c => c.Venue)
                .Where(c => c.EndDateTime >= now && c.StartDateTime <= thirtyDaysFromNow)
                .OrderBy(c => c.StartDateTime)
                .ToListAsync();

            var upcomingBookings = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Venue)
                .Where(b => b.EndDateTime >= now
                            && b.StartDateTime <= thirtyDaysFromNow
                            && b.Status != BookingStatus.Rejected
                            && b.Status != BookingStatus.Cancelled)
                .OrderBy(b => b.StartDateTime)
                .Select(b => new
                {
                    VenueName = b.Venue != null ? b.Venue.Name : "Unknown Venue",
                    b.StartDateTime,
                    b.EndDateTime,
                    b.Status
                })
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine($"CURRENT SERVER DATE & TIME: {now:dddd, MMMM dd, yyyy hh:mm tt}");
            sb.AppendLine($"LIVE SCHEDULE COVERAGE WINDOW: {now:MMMM dd, yyyy} to {thirtyDaysFromNow:MMMM dd, yyyy}.");
            sb.AppendLine();

            sb.AppendLine("=== 1. OFFICIAL PUP VENUES (id is used by tools) ===");
            foreach (var v in venues)
            {
                string status = v.IsRentable ? "Rentable" : "Not Rentable";
                string amenity = string.IsNullOrWhiteSpace(v.Amenity) ? "Not specified" : v.Amenity;
                string guidelines = string.IsNullOrWhiteSpace(v.Guidelines) ? "None" : v.Guidelines;

                sb.AppendLine($"- [id {v.Id}] {v.Name} ({v.Category}) | Location: {v.Location} | Capacity: {v.Capacity} pax | Amenity: {amenity} | Status: {status} | Day 4hr: PHP {v.DayInitialFourHoursFee:N2} (+PHP {v.DayExtensionHourlyRate:N2}/hr) | Night 4hr: PHP {v.NightInitialFourHoursFee:N2} (+PHP {v.NightExtensionHourlyRate:N2}/hr) | Guidelines: {guidelines}");
            }

            sb.AppendLine();
            sb.AppendLine("=== 2. UPCOMING CALENDAR EVENTS & HOLIDAYS (NEXT 30 DAYS) ===");
            if (upcomingEvents.Count == 0)
            {
                sb.AppendLine("- No holidays or special university events scheduled in the next 30 days.");
            }
            else
            {
                foreach (var ev in upcomingEvents)
                {
                    string scope = ev.Venue != null ? ev.Venue.Name : "All Campus Venues";
                    string blockNote = ev.BlocksVenues ? "BLOCKS RESERVATIONS" : "Informational only";
                    sb.AppendLine($"- [{ev.EventType}] {ev.Title} ({scope}) | {ev.StartDateTime:MMM dd, yyyy hh:mm tt} to {ev.EndDateTime:MMM dd, yyyy hh:mm tt} | {blockNote}");
                }
            }

            sb.AppendLine();
            sb.AppendLine("=== 3. ACTIVE VENUE BOOKINGS (NEXT 30 DAYS, SCHEDULE SLOTS ONLY) ===");
            if (upcomingBookings.Count == 0)
            {
                sb.AppendLine("- No active bookings in the next 30 days.");
            }
            else
            {
                foreach (var b in upcomingBookings)
                {
                    sb.AppendLine($"- {b.VenueName} | {b.StartDateTime:MMM dd, yyyy hh:mm tt} to {b.EndDateTime:MMM dd, yyyy hh:mm tt} | Status: {b.Status}");
                }
            }

            return sb.ToString();
        }
    }
}
