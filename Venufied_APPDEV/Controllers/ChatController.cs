using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Controllers
{
    public class ChatAskRequest
    {
        public string Message { get; set; } = string.Empty;
    }

    public class ChatController : Controller
    {
        private static readonly HttpClient _httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(25)
        };

        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public ChatController(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // POST /Chat/Ask
        [HttpPost]
        public async Task<IActionResult> Ask([FromBody] ChatAskRequest? request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Message))
            {
                return Json(new
                {
                    reply = "Please type a question first so I can help you with PUP venues or schedules!"
                });
            }

            string? apiKey = _configuration["GeminiSettings:ApiKey"];
            string model = _configuration["GeminiSettings:Model"] ?? "gemini-3.5-flash-lite";

            // Skip-if-empty safety guard (matches your EmailService pattern)
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return Json(new
                {
                    reply = "The AI assistant is currently in offline mode because no Gemini API key is configured yet."
                });
            }

            try
            {
                // 1. Gather live 30-day context from SQL Server
                string liveSnapshot = await BuildLiveCampusSnapshotAsync();
                string systemPrompt = BuildSystemInstruction(liveSnapshot);

                // 2. Try primary model first; if Google returns 503/429, automatically fall back
                string[] modelsToTry = new[] { model, "gemini-2.5-flash-lite" }
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();

                string? responseJson = null;

                foreach (string currentModel in modelsToTry)
                {
                    object generationConfig = currentModel.StartsWith("gemini-3", StringComparison.OrdinalIgnoreCase)
                        ? new { maxOutputTokens = 2048, thinkingConfig = new { thinkingLevel = "MINIMAL" } }
                        : new { maxOutputTokens = 2048 };

                    var payload = new
                    {
                        system_instruction = new
                        {
                            parts = new[] { new { text = systemPrompt } }
                        },
                        contents = new[]
                        {
                            new
                            {
                                role = "user",
                                parts = new[] { new { text = request.Message.Trim() } }
                            }
                        },
                        generationConfig
                    };

                    string endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{currentModel}:generateContent";

                    using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint);
                    httpRequest.Headers.Add("x-goog-api-key", apiKey);
                    httpRequest.Content = new StringContent(
                        JsonSerializer.Serialize(payload),
                        Encoding.UTF8,
                        "application/json");

                    using var httpResponse = await _httpClient.SendAsync(httpRequest);
                    string body = await httpResponse.Content.ReadAsStringAsync();

                    if (httpResponse.IsSuccessStatusCode)
                    {
                        responseJson = body;
                        break; // Success! Stop looping.
                    }

                    int statusCode = (int)httpResponse.StatusCode;
                    if (statusCode == 503 || statusCode == 429)
                    {
                        continue; // Busy or rate-limited — automatically try the backup model
                    }

                    break; // Other error (e.g., bad key) — no need to retry
                }

                if (string.IsNullOrWhiteSpace(responseJson))
                {
                    return Json(new
                    {
                        reply = "Gemini is experiencing high traffic right now. Please wait a few seconds and ask again!"
                    });
                }

                // 3. Unpack ALL text parts from candidates[0].content.parts
                using var doc = JsonDocument.Parse(responseJson);
                var replyBuilder = new StringBuilder();

                if (doc.RootElement.TryGetProperty("candidates", out var candidates)
                    && candidates.GetArrayLength() > 0
                    && candidates[0].TryGetProperty("content", out var content)
                    && content.TryGetProperty("parts", out var parts))
                {
                    foreach (var part in parts.EnumerateArray())
                    {
                        if (part.TryGetProperty("thought", out var isThought)
                            && isThought.ValueKind == JsonValueKind.True)
                        {
                            continue;
                        }

                        if (part.TryGetProperty("text", out var textElement))
                        {
                            replyBuilder.Append(textElement.GetString());
                        }
                    }
                }

                string aiReply = replyBuilder.ToString().Trim();

                return Json(new
                {
                    reply = string.IsNullOrWhiteSpace(aiReply)
                        ? "I couldn't generate a response for that. Please try rephrasing your question."
                        : aiReply
                });
            }
            catch
            {
                return Json(new
                {
                    reply = "The AI assistant is temporarily unavailable. You can still browse /Venues or /CalendarEvents directly!"
                });
            }
        }

        private static string BuildSystemInstruction(string liveSnapshot)
        {
            return $"""
                You are the official read-only AI Assistant for Venufied, the PUP Venue Reservation and Scheduling System managed by FAMO (Facilities Management Office).

                OFFICIAL PUP 2025 BOR RENTAL MATRIX RULES:
                - Standard rental is a 4-hour initial block (often PHP 0.00 / free for PUP daytime bookings, depending on the venue).
                - Maximum extension is 3 extra hours (7 hours total maximum per booking).
                - Daytime window: 8:00 AM to 5:00 PM.
                - Nighttime window: 8:00 PM to 12:00 MN (only available for venues that have Night rates).
                - Only venues marked "Rentable" can be reserved.
                - You are READ-ONLY: you cannot create, approve, reject, or cancel bookings. Direct users to /Bookings/Create to submit a request.
                - BOOKING STAGES: Pending (shown to users as "Submitted"), Endorsed, Assessed, and Paid are requests still in progress. Only Confirmed reserves the slot.
                - STRICT 30-DAY SCHEDULE LIMIT: You ONLY have live booking and holiday data up to the exact "LIVE SCHEDULE COVERAGE WINDOW" end date shown below. If a user asks whether a venue is free or available on ANY date AFTER that end date, you MUST NOT say it is available or has no bookings—politely state that you can only check live schedules up to that end date and direct them to /CalendarEvents to check later dates.
                - Use plain text only. Do NOT use Markdown symbols like ** or *. Use a dash (-) or bullet (•) for lists, with each list item on its own line.
                - Keep answers concise, friendly, and clear (2-4 short sentences or a brief bullet list).

                LIVE CAMPUS SNAPSHOT:
                {liveSnapshot}
                """;
        }

        private async Task<string> BuildLiveCampusSnapshotAsync()
        {
            DateTime now = DateTime.Now;
            DateTime thirtyDaysFromNow = now.AddDays(30);

            // 1. Live PUP Venues (specs, rates, rentable flag, guidelines)
            var venues = await _context.Venues
                .AsNoTracking()
                .OrderBy(v => v.Name)
                .ToListAsync();

            // 2. Upcoming Holidays & University Events (next 30 days)
            var upcomingEvents = await _context.CalendarEvents
                .AsNoTracking()
                .Include(c => c.Venue)
                .Where(c => c.EndDateTime >= now && c.StartDateTime <= thirtyDaysFromNow)
                .OrderBy(c => c.StartDateTime)
                .ToListAsync();

            // 3. Active Bookings (next 30 days — STRICT DATA MINIMIZATION)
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
            sb.AppendLine($"LIVE SCHEDULE COVERAGE WINDOW: {now:MMMM dd, yyyy} to {thirtyDaysFromNow:MMMM dd, yyyy} ONLY (NO booking or holiday data exists here for any date after {thirtyDaysFromNow:MMMM dd, yyyy}).");
            sb.AppendLine();

            sb.AppendLine("=== 1. OFFICIAL PUP VENUES ===");
            foreach (var v in venues)
            {
                string status = v.IsRentable ? "Rentable" : "Not Rentable";
                string amenity = string.IsNullOrWhiteSpace(v.Amenity) ? "Not specified" : v.Amenity;
                string guidelines = string.IsNullOrWhiteSpace(v.Guidelines) ? "None" : v.Guidelines;

                sb.AppendLine($"- {v.Name} ({v.Category}) | Location: {v.Location} | Capacity: {v.Capacity} pax | Amenity: {amenity} | Status: {status} | Day 4hr: PHP {v.DayInitialFourHoursFee:N2} (+PHP {v.DayExtensionHourlyRate:N2}/hr) | Night 4hr: PHP {v.NightInitialFourHoursFee:N2} (+PHP {v.NightExtensionHourlyRate:N2}/hr) | Guidelines: {guidelines}");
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
            sb.AppendLine("=== 3. ACTIVE VENUE BOOKINGS (NEXT 30 DAYS — SCHEDULE SLOTS ONLY) ===");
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
