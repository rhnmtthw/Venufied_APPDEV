# Frontend handoff: booking workflow, FAMO dashboard, PDF viewer

This is for whoever builds the real views. The backend is in `main` (plus one small change on `chore/booking-polish-backend`).
The plain test views for all of it live on `playground/test-views`. Use them as a working reference: copy the logic, restyle freely.

The views currently on `main` are the older ones. `Create` and `Details` on `main` no longer match the backend (for example, Details still posts to an `Approve` action that was removed).

## 1. View files: what is on main vs. what is new

| File | On `main`? | What changed on `playground/test-views` |
|---|---|---|
| `Views/Bookings/Create.cshtml` | Yes (old) | No PDF upload at create time any more. Fields moved into `_BookingFields`. New **Availability check** box. |
| `Views/Bookings/Edit.cshtml` | **New** | Edit form for the owner while the booking is Submitted. Reuses `_BookingFields`. |
| `Views/Bookings/_BookingFields.cshtml` | **New** | Shared Create/Edit fields, incl. signatories and the equipment list (`equipNames`, `equipWattages`, `equipHours`). |
| `Views/Bookings/Details.cshtml` | Yes (old) | Stepper, cancellation countdown, user forms (upload signed PDFs, submit O.R.), FAMO forms per stage, competing-requests warning, **split-screen PDF viewer**. |
| `Views/Bookings/_FamoPdfViewer.cshtml` | **New** | The PDF pane of the split screen (see section 3). |
| `Views/Bookings/Index.cshtml` | Yes (old) | **Venue filter**, dashboard queue banner, list grouped by stage, **Conflicts** section (see section 4). |
| `Views/Dashboard/Index.cshtml` | **New** | FAMO dashboard (see section 4). |
| `Views/Shared/_BookingStepper.cshtml` | **New** | Progress stepper used on Details. |
| `Views/Shared/_VenufiedStatusBadge.cshtml` | Yes | Handles the new statuses. `Pending` is shown as **"Submitted"**. |
| `Views/Shared/_Layout.cshtml` | Yes | One line: "Dashboard" link in the Admin menu. |
| `Views/UserAccounts/Delete.cshtml`, `ForceDelete.cshtml` | **New on playground** | The controller actions exist on `main` but these views were missing. |
| `wwwroot/js/booking-create.js` | Yes | Adds the Availability check logic (see section 2). |

## 2. Create page: Availability check (smart recommendations)

- Markup: an `<aside data-recommendations>` in `Create.cshtml`. The form has `data-conflict-url="@Url.Action("CheckConflict", "Bookings")"`.
- Script: bottom of `booking-create.js`. Runs when venue, start, end or attendees change (400 ms debounce).
- Endpoint: `GET /Bookings/CheckConflict?venueId=7&start=2027-02-10T09:00&end=2027-02-10T12:00&expectedAttendees=50` returns JSON:
  - `hasAnyConflict`, `hasApprovedConflict`, `hasPendingConflict`, `hasBlockingCalendarEvent`, `conflictMessage`
  - `sameVenueFreeSlots[]`: `start`, `end` (`yyyy-MM-ddTHH:mm`), `displayRange`
  - `alternativeVenues[]`: `venueId`, `venueName`, `category`, `location`, `capacity`, `amenity`, `estimatedFee`
- What it shows: the conflict message; buttons for free times that day (click fills start/end, keeping the requested length); up to 5 other free venues with a "Use this venue" button (click sets the venue dropdown).
- Only on Create. Don't add it to Edit: the endpoint would count the booking being edited as its own conflict.

## 3. Details page (FAMO): split-screen PDF viewer

- `_FamoPdfViewer.cshtml` takes the `Booking` as model. In `Details.cshtml` it sits in a 2-column grid: documents on the left, the FAMO review forms on the right. It only shows when FAMO has an action on the booking.
- Tabs: **Signed FaMO form** (`EndorsementPdfPath`), **Approved event request** (`ApprovedEventRequestPdfPath`), **Generated FaMO form**. Missing uploads are skipped.
- The generated form uses `GET /Bookings/DownloadFamoForm/{id}?inline=true`, which shows the PDF in the browser instead of downloading it. Without `inline=true` it still downloads. This option is on `chore/booking-polish-backend` (not in `main` yet).

Details page flags the controller sends (show a form only when its flag is true):
`CanUserCancel`, `CancellationDeadline`, `CanSubmitPayment`, `CanEdit`, `CanDelete` (owner) and `CanReturnForReupload`, `CanAssessFees`, `CanVerifyPayment`, `CanConfirm`, `CanReject`, `CompetingPendingBookings`, `HasApprovedOverlap` (FAMO).

## 4. FAMO dashboard and Bookings filters

**Dashboard** `GET /Dashboard` (Admin only). Model: `DashboardSummary` with `ToAssessCount`, `ToVerifyPaymentCount`, `ToConfirmCount`, `ConflictSlotCount`, `ConfirmedThisWeekCount`, `FeesThisMonth`, `WeekStart`, `MonthStart`, and `TopVenues` (top 5: `VenueId`, `VenueName`, `ActiveCount`, `ConflictSlotCount`).
Every number links to the Bookings page, already filtered. The dashboard only summarizes; details stay in Bookings.

**Bookings Index** query parameters (all optional, can be combined):

| Param | Example | Meaning |
|---|---|---|
| `searchTerm` | `?searchTerm=orientation` | Existing text search |
| `status` | `?status=Endorsed` | Existing status filter |
| `venueId` | `?venueId=7` | **New.** One venue. Also groups the list by stage, and (FAMO) shows the Conflicts section |
| `queue` | `?queue=ToAssess` | **New, FAMO only.** `ToAssess`, `ToVerifyPayment`, `ToConfirm`, `Conflicts`, `Active`, `ConfirmedThisWeek`, `FeesThisMonth` |

New ViewBag values on Index: `VenueOptions` (SelectList for the venue dropdown), `SelectedVenueName`, `StageOrder` (workflow order for grouping), `StageLabels` (status → label, e.g. Pending → "Submitted"), `ConflictGroups` (FAMO + venue chosen). `ViewData["QueueLabel"]` holds the banner text for a queue.

**Conflicts section**: each `BookingConflictGroup` has `VenueName`, `VenueCapacity`, `Start`, `End` and `Entries`. Each entry has the `Booking` and `IsFirstInLine`. Show the requests side by side with submitted time (`CreatedAtUtc`, convert to local), stage, attendees vs. capacity, the "First in line" label and a link to the booking. "First in line" is only a hint (most progressed, then earliest submitted). The system doesn't pick a winner; FAMO does.

## 5. Status names

Enum → label: `Pending` → **Submitted**, `Endorsed`, `Assessed`, `Paid`, `Confirmed`, `Rejected`, `Cancelled`.
Workflow: Submitted → (upload signed PDFs) Endorsed → (FAMO assesses fees) Assessed → (user enters O.R., FAMO verifies) Paid → Confirmed. Zero-fee bookings go straight from Assessed to Confirmed.
