# Frontend notes

## Theme and shared components

`Venufied_APPDEV/wwwroot/css/site.css` is the source for design tokens: Inter typography, maroon and warm-neutral colors, spacing, radii, shadows, focus rings, and status colors. Update tokens there when changing the theme. Reuse tokens instead of adding one-off component values.

`venufied-components.css` contains shared component foundations and responsive behavior. `accounts.css` contains account-form refinements. `polish.css` contains cross-page layout and visual refinements. The shared layout loads these after `site.css` in that order.

Shared Razor components live in `Venufied_APPDEV/Views/Shared`: `_VenufiedAlerts`, `_VenufiedIcon`, `_ConfirmModal`, `_Notifications`, `_ChatAssistant`, `_VenufiedPageHeader`, `_VenufiedBreadcrumb`, `_VenufiedEmptyState`, `_VenufiedStatusBadge`, `_VenufiedVenueCard`, `_VenufiedCalendarLegend`, and `_BookingStepper`. Account forms use `_VenufiedAuthLayout` and `_AccountPassword`; venue and calendar forms use their fields partials.

`site.js` handles confirmation dialogs. `venufied.js` handles shared navigation and page interactions. Feature scripts are `account.js`, `venues.js`, `calendar.js`, `booking-create.js`, `bookings.js`, `notifications.js`, and `chat.js`. FullCalendar is loaded only on the calendar page. Notification and chat scripts use existing server endpoints. No email preference page is currently provided.

## Booking workflow and dashboard

The current booking workflow uses `Pending`, `Endorsed`, `Assessed`, `Paid`, `Confirmed`, `Rejected`, and `Cancelled`. The status badge displays `Pending` as **Submitted**; `Endorsed` and `Assessed` use the in-progress style, while `Paid` and `Confirmed` use the completed style.

`Bookings/Create` and `Bookings/Edit` share `_BookingFields`. Create does not collect PDFs: the requester downloads the generated FaMO form and uploads both signed PDFs from Details. Create also calls `GET /Bookings/CheckConflict` after venue, schedule, or attendee changes. Keep this availability recommendation on Create only; Edit must not call it because the booking being edited would conflict with itself.

Details uses the controller flags to show the relevant requester or FAMO form. FAMO review actions post to `ReturnForReupload`, `AssessFees`, `VerifyPayment`, `Confirm`, or `Reject`; requester forms post to `UploadSignedForms`, `SubmitPayment`, `Edit`, `Delete`, or `Cancel` as permitted. There is no `Approve` action. The FAMO PDF viewer uses `GET /Bookings/DownloadFamoForm/{id}?inline=true` for the generated document, and normal downloads omit `inline=true`.

The Admin-only `/Dashboard` summarizes review queues and venue activity. Its links filter `/Bookings` with `queue` and optional `venueId`. Bookings also accepts `searchTerm`, `status`, `venueId`, and `queue`; when FAMO selects a venue, the list is grouped by workflow stage and overlapping requests are shown with the `First in line` hint. That hint does not choose a booking for FAMO.

## Layout and accessibility

The shared layout provides the skip link, responsive navigation, alert region, footer, confirmation dialog, notifications, and chat interface. Logout must remain a POST form with an antiforgery token. Keep admin navigation behind the admin role check, preserve native option lists, and keep controls at least 44px high with visible keyboard focus.
