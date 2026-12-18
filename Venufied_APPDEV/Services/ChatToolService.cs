using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    public class ChatToolService : IChatToolService
    {
        private const string DateFormat = "yyyy-MM-ddTHH:mm";

        private readonly ApplicationDbContext _context;
        private readonly IBookingService _bookingService;

        public ChatToolService(ApplicationDbContext context, IBookingService bookingService)
        {
            _context = context;
            _bookingService = bookingService;
        }

        public IReadOnlyList<object> GetFunctionDeclarations()
        {
            return new object[]
            {
                new
                {
                    name = "check_venue_availability",
                    description = "Checks whether a PUP venue is free for a date and time range. Returns conflicts, free slots on the same day, and alternative venues. Use it for any date, including dates beyond the live snapshot.",
                    parameters = new
                    {
                        type = "OBJECT",
                        properties = new Dictionary<string, object>
                        {
                            ["venue_id"] = Prop("INTEGER", "The venue Id from the venue list."),
                            ["start"] = Prop("STRING", "Start time in the format yyyy-MM-ddTHH:mm."),
                            ["end"] = Prop("STRING", "End time in the format yyyy-MM-ddTHH:mm."),
                            ["expected_attendees"] = Prop("INTEGER", "Number of expected attendees. Use 1 if unknown.")
                        },
                        required = new[] { "venue_id", "start", "end" }
                    }
                },
                new
                {
                    name = "estimate_venue_fee",
                    description = "Estimates the venue rental fee for a venue and time range, applying the PUP 4-hour block, 7-hour maximum and night-window rules.",
                    parameters = new
                    {
                        type = "OBJECT",
                        properties = new Dictionary<string, object>
                        {
                            ["venue_id"] = Prop("INTEGER", "The venue Id from the venue list."),
                            ["start"] = Prop("STRING", "Start time in the format yyyy-MM-ddTHH:mm."),
                            ["end"] = Prop("STRING", "End time in the format yyyy-MM-ddTHH:mm.")
                        },
                        required = new[] { "venue_id", "start", "end" }
                    }
                },
                new
                {
                    name = "list_my_bookings",
                    description = "Lists the logged-in user's own most recent booking requests with their status.",
                    parameters = new
                    {
                        type = "OBJECT",
                        properties = new Dictionary<string, object>()
                    }
                },
                new
                {
                    name = "get_my_booking_status",
                    description = "Gets the status and FaMO remarks for one of the logged-in user's own bookings.",
                    parameters = new
                    {
                        type = "OBJECT",
                        properties = new Dictionary<string, object>
                        {
                            ["booking_id"] = Prop("INTEGER", "The booking Id belonging to this user.")
                        },
                        required = new[] { "booking_id" }
                    }
                },
                new
                {
                    name = "prepare_booking_draft",
                    description = "Checks a booking request with the same rules as the booking form and prepares a DRAFT for the user to review. This does NOT save anything. Only call it once you have every required detail from the user. Ask the user for anything missing, such as the contact number.",
                    parameters = new
                    {
                        type = "OBJECT",
                        properties = new Dictionary<string, object>
                        {
                            ["venue_id"] = Prop("INTEGER", "The rentable venue Id."),
                            ["start"] = Prop("STRING", "Start time in the format yyyy-MM-ddTHH:mm."),
                            ["end"] = Prop("STRING", "End time in the format yyyy-MM-ddTHH:mm."),
                            ["expected_attendees"] = Prop("INTEGER", "Number of expected attendees."),
                            ["nature_of_activity"] = Prop("INTEGER", "1 = Administrative Office, 2 = Subject / Academic Requirement, 3 = Student Org Non-Academic Activity, 4 = Research / Extension Activity."),
                            ["event_title"] = Prop("STRING", "Short title of the event."),
                            ["purpose"] = Prop("STRING", "Purpose of the event."),
                            ["contact_number"] = Prop("STRING", "Contact number of the person in charge. Ask the user for this."),
                            ["requesting_party_or_org"] = Prop("STRING", "Requesting party or organization. Optional; defaults to the user's department or organization."),
                            ["person_in_charge"] = Prop("STRING", "Person in charge. Optional; defaults to the user's full name."),
                            ["position"] = Prop("STRING", "Position of the person in charge. Optional; defaults to the user's organization or position."),
                            ["endorser_or_adviser_name"] = Prop("STRING", "Endorser or adviser name. Required for some activity types."),
                            ["secondary_endorser_name"] = Prop("STRING", "Secondary endorser name. Required for some activity types."),
                            ["approver_name"] = Prop("STRING", "Approver name. Required for every activity type.")
                        },
                        required = new[] { "venue_id", "start", "end", "expected_attendees", "nature_of_activity", "event_title", "purpose", "contact_number" }
                    }
                }
            };
        }

        public async Task<ChatToolResult> ExecuteAsync(string name, JsonObject args, int userId)
        {
            return name switch
            {
                "check_venue_availability" => await CheckAvailabilityAsync(args),
                "estimate_venue_fee" => await EstimateFeeAsync(args),
                "list_my_bookings" => await ListMyBookingsAsync(userId),
                "get_my_booking_status" => await GetMyBookingStatusAsync(args, userId),
                "prepare_booking_draft" => await PrepareBookingDraftAsync(args, userId),
                _ => Error($"Unknown tool '{name}'.")
            };
        }

        private async Task<ChatToolResult> CheckAvailabilityAsync(JsonObject args)
        {
            int venueId = ArgInt(args, "venue_id");
            DateTime? start = ArgDate(args, "start");
            DateTime? end = ArgDate(args, "end");
            int attendees = Math.Max(1, ArgInt(args, "expected_attendees", 1));

            if (start == null || end == null || end <= start)
            {
                return Error("Please give a valid start and end time, with the end after the start.");
            }

            var venue = await _context.Venues.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == venueId && v.IsRentable);
            if (venue == null)
            {
                return Error("That venue was not found or is not rentable.");
            }

            var check = await _bookingService.CheckConflictAndRecommendationsAsync(
                venueId, start.Value, end.Value, attendees);

            return Ok(new
            {
                venue = venue.Name,
                hasAnyConflict = check.HasAnyConflict,
                conflictMessage = check.ConflictMessage,
                freeSlotsSameDay = check.SameVenueFreeSlots.Select(s => s.DisplayRange),
                alternativeVenues = check.AlternativeVenues.Select(v => new
                {
                    venueId = v.VenueId,
                    venueName = v.VenueName,
                    capacity = v.Capacity,
                    estimatedFee = v.EstimatedFee
                })
            });
        }

        private async Task<ChatToolResult> EstimateFeeAsync(JsonObject args)
        {
            int venueId = ArgInt(args, "venue_id");
            DateTime? start = ArgDate(args, "start");
            DateTime? end = ArgDate(args, "end");

            if (start == null || end == null)
            {
                return Error("Please give a valid start and end time.");
            }

            var venue = await _context.Venues.AsNoTracking()
                .FirstOrDefaultAsync(v => v.Id == venueId && v.IsRentable);
            if (venue == null)
            {
                return Error("That venue was not found or is not rentable.");
            }

            var fee = _bookingService.CalculateEstimatedVenueFee(venue, start.Value, end.Value);
            return Ok(new
            {
                venue = venue.Name,
                isValid = fee.IsValid,
                estimatedFee = fee.EstimatedFee,
                problem = fee.ErrorMessage
            });
        }

        private async Task<ChatToolResult> ListMyBookingsAsync(int userId)
        {
            var bookings = await _context.Bookings.AsNoTracking()
                .Include(b => b.Venue)
                .Where(b => b.UserAccountId == userId)
                .OrderByDescending(b => b.StartDateTime)
                .Take(10)
                .ToListAsync();

            return Ok(new
            {
                bookings = bookings.Select(b => new
                {
                    bookingId = b.Id,
                    eventTitle = b.EventTitle,
                    venue = b.Venue != null ? b.Venue.Name : "Unknown venue",
                    start = b.StartDateTime.ToString(DateFormat, CultureInfo.InvariantCulture),
                    end = b.EndDateTime.ToString(DateFormat, CultureInfo.InvariantCulture),
                    status = FriendlyStatus(b.Status)
                })
            });
        }

        private async Task<ChatToolResult> GetMyBookingStatusAsync(JsonObject args, int userId)
        {
            int bookingId = ArgInt(args, "booking_id");

            var booking = await _context.Bookings.AsNoTracking()
                .Include(b => b.Venue)
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserAccountId == userId);
            if (booking == null)
            {
                return Error("No booking with that Id was found in your account.");
            }

            return Ok(new
            {
                bookingId = booking.Id,
                eventTitle = booking.EventTitle,
                venue = booking.Venue != null ? booking.Venue.Name : "Unknown venue",
                status = FriendlyStatus(booking.Status),
                famoRemarks = booking.FamoRemarks
            });
        }

        private async Task<ChatToolResult> PrepareBookingDraftAsync(JsonObject args, int userId)
        {
            int nature = ArgInt(args, "nature_of_activity");
            if (nature < 1 || nature > 4)
            {
                return Error("nature_of_activity must be 1, 2, 3 or 4.");
            }

            var user = await _context.UserAccounts.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            string personInCharge = ArgString(args, "person_in_charge") ?? user?.FullName ?? string.Empty;
            string position = ArgString(args, "position") ?? user?.OrgOrPosition ?? string.Empty;
            string requesting = ArgString(args, "requesting_party_or_org")
                ?? user?.DepartmentOrOffice ?? user?.OrgOrPosition ?? string.Empty;

            var draft = new ChatBookingDraft
            {
                VenueId = ArgInt(args, "venue_id"),
                StartDateTime = ArgDate(args, "start") ?? default,
                EndDateTime = ArgDate(args, "end") ?? default,
                ExpectedAttendees = ArgInt(args, "expected_attendees", 1),
                NatureOfActivity = (NatureOfActivity)nature,
                EventTitle = ArgString(args, "event_title") ?? string.Empty,
                Purpose = ArgString(args, "purpose") ?? string.Empty,
                ContactNumber = ArgString(args, "contact_number") ?? string.Empty,
                RequestingPartyOrOrg = requesting,
                PersonInCharge = personInCharge,
                Position = position,
                EndorserOrAdviserName = ArgString(args, "endorser_or_adviser_name"),
                SecondaryEndorserName = ArgString(args, "secondary_endorser_name"),
                ApproverName = ArgString(args, "approver_name")
            };

            var validation = await _bookingService.ValidateNewBookingAsync(draft.ToBooking(userId));
            if (!validation.IsValid)
            {
                return new ChatToolResult
                {
                    Payload = new
                    {
                        ok = false,
                        draftReady = false,
                        problems = validation.Errors.Select(e => e.Message)
                    }
                };
            }

            draft.VenueName = validation.Venue!.Name;
            draft.EstimatedFee = validation.EstimatedFee;

            return new ChatToolResult
            {
                Payload = new
                {
                    ok = true,
                    draftReady = true,
                    note = "Draft is ready but NOT saved. Ask the user to press Confirm to submit it.",
                    venue = draft.VenueName,
                    start = draft.StartDateTime.ToString(DateFormat, CultureInfo.InvariantCulture),
                    end = draft.EndDateTime.ToString(DateFormat, CultureInfo.InvariantCulture),
                    estimatedFee = draft.EstimatedFee
                },
                Draft = draft
            };
        }

        private static object Prop(string type, string description) => new { type, description };

        private static ChatToolResult Ok(object payload) => new() { Payload = new { ok = true, data = payload } };

        private static ChatToolResult Error(string message) => new() { Payload = new { ok = false, error = message } };

        private static string FriendlyStatus(BookingStatus status)
        {
            return status == BookingStatus.Pending ? "Submitted" : status.ToString();
        }

        private static int ArgInt(JsonObject args, string key, int fallback = 0)
        {
            var node = args[key];
            if (node == null) return fallback;
            if (node is JsonValue value && value.TryGetValue(out int number)) return number;
            if (node is JsonValue text && int.TryParse(text.ToString(), out int parsed)) return parsed;
            return fallback;
        }

        private static string? ArgString(JsonObject args, string key)
        {
            string? text = args[key]?.ToString();
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private static DateTime? ArgDate(JsonObject args, string key)
        {
            string? text = ArgString(args, key);
            if (text != null
                && DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
            {
                return parsed;
            }
            return null;
        }
    }
}
