# Frontend notes

## Theme and shared components

`Venufied_APPDEV/wwwroot/css/site.css` is the source for design tokens: Inter typography, maroon and warm-neutral colors, spacing, radii, shadows, focus rings, and status colors. Update tokens there when changing the theme. Reuse tokens instead of adding one-off component values.

`venufied-components.css` contains shared component foundations and responsive behavior. `accounts.css` contains account-form refinements. `polish.css` contains cross-page layout and visual refinements. The shared layout loads these after `site.css` in that order.

Shared Razor components live in `Venufied_APPDEV/Views/Shared`: `_VenufiedAlerts`, `_VenufiedIcon`, `_ConfirmModal`, `_Notifications`, `_ChatAssistant`, `_VenufiedPageHeader`, `_VenufiedBreadcrumb`, `_VenufiedEmptyState`, `_VenufiedStatusBadge`, `_VenufiedVenueCard`, and `_VenufiedCalendarLegend`. Account forms use `_VenufiedAuthLayout` and `_AccountPassword`; venue and calendar forms use their fields partials.

`site.js` handles confirmation dialogs. `venufied.js` handles shared navigation and page interactions. Feature scripts are `account.js`, `venues.js`, `calendar.js`, `booking-create.js`, `bookings.js`, `notifications.js`, and `chat.js`. FullCalendar is loaded only on the calendar page. Notification and chat scripts use existing server endpoints. No email preference page is currently provided.

## Current booking backend contract

This checkout currently uses `Pending`, `Approved`, `Rejected`, and `Cancelled` booking statuses. Create still requires the `endorsementPdf` upload and uses `PreviewFee`; the current controller exposes `Approve`, `Reject`, and `Cancel`. Keep those field names, routes, and antiforgery tokens intact while this backend version is active.

The newer booking handoff describes an edit flow, conflict recommendations, signed and approved PDF fields, payment and confirmation stages, queue filters, conflict groups, and a FAMO dashboard. The matching controller actions and model properties are not available in this checkout. Add those views after the corresponding backend changes are available. Do not add forms that post to missing actions or remove the required create-time PDF upload before the controller changes.

## Layout and accessibility

The shared layout provides the skip link, responsive navigation, alert region, footer, confirmation dialog, notifications, and chat interface. Logout must remain a POST form with an antiforgery token. Keep admin navigation behind the admin role check, preserve native option lists, and keep controls at least 44px high with visible keyboard focus.
