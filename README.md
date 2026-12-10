# Venufied (`Venufied_APPDEV`)

PUP FAMO Venue Reservation & Scheduling System built with **ASP.NET Core MVC**, **Entity Framework Core (SQL Server LocalDB)**, and **Cookie Authentication**.

**Backend Status:** Complete and merged into `main`.

---

## 1. Quick Start & Git Workflow

1. **Branching Rule:** Always branch off `main` (`git checkout main && git pull origin main && git checkout -b feature/your-task`). **Never push directly to `main`** (PR required).
2. **Run Locally:** Open `Venufied_APPDEV.sln` in Visual Studio 2022 and press **F5**.
3. **Auto-Setup (`Data/DbInitializer.cs`):** Startup automatically runs EF Core migrations on `(localdb)\mssqllocaldb` (`VenufiedDb`) and seeds:
   * **Default FAMO Admin:** `famo.admin@pup.edu.ph` / `FamoAdmin@2026`
   * **26 Official PUP Venues:** Pre-loaded with capacities, categories, amenities, and PUP Revised Rental Matrix rates (no duplicates on restart).
4. **Admin Registration Token:** Configured in `appsettings.json` under `"AdminInviteToken"` (default: `VENUFIED-FAMO-2026`).

---

## 2. Project Structure & Core Business Rules

* **`Models/` & `Data/ApplicationDbContext.cs`** (4 SQL Server Tables):
  * **`UserAccount`:** Roles (`Student`, `EmployeeFaculty`, `Admin`), unique `Email` & `IdNumber`, PBKDF2 password hashing, and 6-digit email OTP (15-min UTC expiry).
  * **`Venue`:** Based on PUP's Feb 2025 Rental Matrix—4-hour initial block (₱0 daytime for PUP users) + per-hour extension (max 3 hrs / 7 hrs total), nullable night rates (8:00 PM–12:00 MN), and `IsRentable` flag.
  * **`Booking`:** Single-Upload MVP—captures Section 1–2 FaMO form fields + required **Endorsement PDF** (saved to `wwwroot/uploads/endorsements/`). Tracks `EstimatedVenueRentalFee`, FAMO-assessed `AssessedEnergyFee`, `FinalTotalFee`, waiver flags, schedule/holiday/capacity warning flags, `BookingStatus` (`Pending`, `Approved`, `Rejected`, `Cancelled`), and `FamoRemarks`.
  * **`CalendarEvent`:** `Holiday` or `UniversityEvent`, `BlocksVenues` flag, and nullable `VenueId` (`null` = campus-wide).
* **`Services/IBookingService.cs` & `BookingService.cs`** *(SOLID / DI)*:
  * Handles PUP fee math, 7-hour max validation, and overlap/holiday/capacity warning checks.
  * Enforces the **48-hour self-cancellation rule** for requesters.

---

## 3. Frontend Integration Cheat Sheet

### Auth & Roles (`VenufiedCookie`, 8-hour expiry)
* **Roles:** `Student`, `EmployeeFaculty`, `Admin`
* **Razor Checks:** `User.Identity?.IsAuthenticated == true`, `@User.Identity.Name`, `User.IsInRole("Admin")`
* **Logout:** Must be a `POST` form to `/UserAccounts/Logout` (never an `<a>` link).

### `TempData` Alert Keys (Render in `Views/Shared/_Layout.cshtml`)
* `TempData["SuccessMessage"]` — Green alert (saved, approved, verified)
* `TempData["InfoMessage"]` — Blue alert (OTP resent, status info)
* `TempData["WarningMessage"]` — Yellow alert (schedule/holiday/capacity conflict warnings)
* `TempData["ErrorMessage"]` — Red alert (validation blocks, delete blocked, unauthorized)

### File Upload (`Bookings/Create`)
* Form **must** include `enctype="multipart/form-data"`.
* File input **must** use `name="endorsementPdf"` (`.pdf` only).

### FullCalendar.js Unified Feed
* **Endpoint:** `GET /CalendarEvents/GetUnifiedCalendarEvents` (Public)
* **Optional Query Params:** `?start=YYYY-MM-DD&end=YYYY-MM-DD&venueId=1`
* Returns a combined JSON array of **Approved Bookings**, **Holidays**, and **University Events**.

---

## 4. Controller Routes Reference

| Controller | Route | Method | Access | Notes / Required Inputs |
| :--- | :--- | :--- | :--- | :--- |
| **UserAccounts** | `/UserAccounts/Register` | GET / POST | Public | Accepts `UserAccount` fields + `password` + optional `adminInviteToken`. |
| | `/UserAccounts/VerifyOtp/{id}` | GET / POST | Public | Accepts 6-digit `otpCode`. |
| | `/UserAccounts/ResendOtp/{id}` | POST | Public | Generates a fresh 6-digit OTP (15-min expiry). |
| | `/UserAccounts/Login` | GET / POST | Public | Accepts `email` and `password`; redirects by role. |
| | `/UserAccounts/Logout` | POST | Auth | Clears `VenufiedCookie` (POST form only). |
| | `/UserAccounts/Index`, `Details/{id}` | GET | Admin | Supports `?searchTerm=` (ID, email, or name). |
| **Venues** | `/Venues/Index`, `Details/{id}` | GET | Public | Lists all 26 seeded PUP venues & rates. |
| | `/Venues/Create`, `Edit/{id}` | GET / POST | Admin | Create or update venue details/rates. |
| | `/Venues/ToggleRentable/{id}` | POST | Admin | Toggles `IsRentable` without deleting history. |
| | `/Venues/Delete/{id}` | GET / POST | Admin | Blocked if venue has existing bookings. |
| **CalendarEvents** | `/CalendarEvents/Index`, `Details/{id}` | GET | Public | Lists holidays & university events. |
| | `/CalendarEvents/GetUnifiedCalendarEvents` | GET | Public | Unified JSON feed for FullCalendar.js. |
| | `/CalendarEvents/Create`, `Edit/{id}`, `Delete/{id}` | GET / POST | Admin | Uses `ViewBag.VenueId` dropdown; validates `End > Start`. |
| **Bookings** | `/Bookings/Index`, `Details/{id}` | GET | Auth | Auto-filtered: Users see *My Bookings*; Admins see *all*. |
| | `/Bookings/Create` | GET / POST | Auth | Requires `endorsementPdf`; auto-computes fee & warnings. |
| | `/Bookings/Cancel/{id}` | POST | Auth | Owner or Admin; enforces 48-hour rule for requesters. |
| | `/Bookings/Approve/{id}`, `Reject/{id}` | POST | Admin | Assesses energy fee, waivers, and remarks (required on reject). |