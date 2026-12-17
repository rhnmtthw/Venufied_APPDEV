# Frontend notes

The shared layout uses CSS custom properties in `wwwroot/css/site.css` for the maroon and gold palette, typography, spacing, borders and surfaces. Change those properties to adjust the theme. Shared component styles are in `wwwroot/css/venufied-components.css`.

The live layout uses `_VenufiedAlerts`, `_VenufiedIcon`, and `_ConfirmModal`. Page headings use `_VenufiedPageHeader` and `_VenufiedBreadcrumb`. The venue directory uses `_VenufiedVenueCard`, booking views use `_VenufiedStatusBadge`, and the calendar uses `_VenufiedCalendarLegend`. Account forms use `_VenufiedAuthLayout` and `_AccountPassword`.

FullCalendar is loaded only on the calendar page. Feature-specific scripts are in `wwwroot/js`.
