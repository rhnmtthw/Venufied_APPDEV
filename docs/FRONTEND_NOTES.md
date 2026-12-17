# Frontend notes

The live layout uses Bootstrap and the Venufied theme. Theme colors, typography, spacing, radii, shadows, and numbered badge sizes are CSS custom properties in `Venufied_APPDEV/wwwroot/css/site.css`. Change those properties to update the theme. Shared components and responsive refinements are in `venufied-components.css`, `accounts.css`, and `polish.css`, loaded in that order after `site.css`.

The shared layout uses `_VenufiedAlerts`, `_VenufiedIcon`, `_ConfirmModal`, `_Notifications`, and `_ChatAssistant`. Page headings use `_VenufiedPageHeader` and `_VenufiedBreadcrumb`. The venue directory uses `_VenufiedVenueCard` and `_VenufiedEmptyState`. Booking views use `_VenufiedStatusBadge`, while the calendar uses `_VenufiedCalendarLegend`. Account forms, including password recovery, use `_VenufiedAuthLayout` and `_AccountPassword`. Venue and calendar editing forms use their respective fields partials.

`site.js` handles confirmation dialogs and `venufied.js` handles shared navigation and interactions. Feature scripts are `account.js`, `venues.js`, `calendar.js`, `booking-create.js`, `bookings.js`, `notifications.js`, and `chat.js`. FullCalendar is loaded only on the calendar page. The notification and chat scripts use the existing server endpoints; no email preference page is currently provided.
