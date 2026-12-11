using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            await context.Database.MigrateAsync();

            // 1. Ensure one default FAMO Admin account exists
            const string adminEmail = "famo.admin@pup.edu.ph";
            bool adminExists = await context.UserAccounts
                .AnyAsync(u => u.Email.ToLower() == adminEmail);

            if (!adminExists)
            {
                var adminAccount = new UserAccount
                {
                    IdNumber = "FAMO-ADMIN-001",
                    FullName = "FAMO Administrator",
                    Birthdate = new DateOnly(1990, 1, 1),
                    Email = adminEmail,
                    PasswordHash = HashPassword("FamoAdmin@2026"),
                    Role = UserRole.Admin,
                    DepartmentOrOffice = "Facilities and Maintenance Office (FAMO)",
                    IsEmailVerified = true,
                    CreatedAtUtc = DateTime.UtcNow
                };

                context.UserAccounts.Add(adminAccount);
                await context.SaveChangesAsync();
            }

            // 2. Ensure all official PUP Revised Rental Matrix venues exist and stay in sync
            foreach (var venue in GetDefaultVenues())
            {
                var existing = await context.Venues.FirstOrDefaultAsync(v => v.Name == venue.Name);
                if (existing == null)
                {
                    context.Venues.Add(venue);
                }
                else
                {
                    existing.Category = venue.Category;
                    existing.Location = venue.Location;
                    existing.Capacity = venue.Capacity;
                    existing.Amenity = venue.Amenity;
                    existing.Guidelines = venue.Guidelines;
                    existing.DayInitialFourHoursFee = venue.DayInitialFourHoursFee;
                    existing.DayExtensionHourlyRate = venue.DayExtensionHourlyRate;
                    existing.NightInitialFourHoursFee = venue.NightInitialFourHoursFee;
                    existing.NightExtensionHourlyRate = venue.NightExtensionHourlyRate;
                    existing.IsRentable = venue.IsRentable;
                    existing.UpdatedAtUtc = DateTime.UtcNow;
                }
            }

            await context.SaveChangesAsync();
        }

        private static List<Venue> GetDefaultVenues()
        {
            var now = DateTime.UtcNow;
            const string standardRule = "Initial rental is 4 hours (FREE for PUP users, Day 8:00 AM-5:00 PM incl. ingress/egress); max 3 hours extension. Separate billing for utilities.";
            const string dayNightRule = "Day (8:00 AM-5:00 PM) & Night special event (8:00 PM-12:00 MN) incl. ingress/egress; initial 4 hours + max 3 hours extension. Separate billing for utilities.";

            return new List<Venue>
            {
                // =========================================================
                // 1. AUDITORIUMS AND CONFERENCE HALLS
                // =========================================================
                new Venue
                {
                    Name = "Function Rooms (A/B)",
                    Category = "Auditoriums and Conference Halls",
                    Location = "Student Development Center",
                    Capacity = 100,
                    Amenity = "w/o Aircon",
                    Guidelines = "DO NOT EXIST ANYMORE per PUP Revised Rental Matrix (Feb 12, 2025).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Cafe Hasmin",
                    Category = "Auditoriums and Conference Halls",
                    Location = "M.H. Del Pilar Campus",
                    Capacity = 100,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Cebu Room",
                    Category = "Auditoriums and Conference Halls",
                    Location = "M.H. Del Pilar Campus",
                    Capacity = 100,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "PUP Theatre/Tanghalan ng PUP",
                    Category = "Auditoriums and Conference Halls",
                    Location = "College of Communication",
                    Capacity = 300,
                    Amenity = "W/Aircon",
                    Guidelines = dayNightRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 2000m,
                    NightInitialFourHoursFee = 4000m,
                    NightExtensionHourlyRate = 2000m,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "CAL AVR/Multimedia Room",
                    Category = "Auditoriums and Conference Halls",
                    Location = "South Wing, 4th Floor",
                    Capacity = 100,
                    Amenity = "W/Aircon",
                    Guidelines = "Converted to CCIS LABORATORY OFFICE per PUP Revised Rental Matrix (Feb 12, 2025). Not rentable.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Claro M. Recto Hall",
                    Category = "Auditoriums and Conference Halls",
                    Location = "South Wing, 6th Floor",
                    Capacity = 300,
                    Amenity = "W/Aircon",
                    Guidelines = dayNightRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 2000m,
                    NightInitialFourHoursFee = 8000m,
                    NightExtensionHourlyRate = 4000m,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Manila Room",
                    Category = "Auditoriums and Conference Halls",
                    Location = "M.H. Del Pilar Campus",
                    Capacity = 400,
                    Amenity = "W/Aircon",
                    Guidelines = dayNightRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 2000m,
                    NightInitialFourHoursFee = 8000m,
                    NightExtensionHourlyRate = 4000m,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Bulwagang Balagtas/NALLRC",
                    Category = "Auditoriums and Conference Halls",
                    Location = "NALLRC",
                    Capacity = 800,
                    Amenity = "W/Aircon",
                    Guidelines = dayNightRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 4000m,
                    NightInitialFourHoursFee = 12000m,
                    NightExtensionHourlyRate = 6000m,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "A. Bonifacio Hall",
                    Category = "Auditoriums and Conference Halls",
                    Location = "NALLRC",
                    Capacity = 80,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Accenture",
                    Category = "Auditoriums and Conference Halls",
                    Location = "East Wing, 4th Floor",
                    Capacity = 80,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "CAF AVR/Punungbayan",
                    Category = "Auditoriums and Conference Halls",
                    Location = "East Wing, 5th Floor",
                    Capacity = 80,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "NALLRC Multi Media Room",
                    Category = "Auditoriums and Conference Halls",
                    Location = "NALLRC",
                    Capacity = 60,
                    Amenity = "W/Aircon",
                    Guidelines = "Converted to OPEN UNIVERSITY OFFICE per PUP Revised Rental Matrix (Feb 12, 2025). Not rentable.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },

                // =========================================================
                // 2. CLASSROOMS AND LECTURE HALLS (10 TO 50 PAX CAPACITY)
                // =========================================================
                new Venue
                {
                    Name = "COC Audio Visual Room",
                    Category = "Classrooms and Lecture Halls",
                    Location = "College of Communication",
                    Capacity = 30,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "AVR/Gabriela Silang Hall",
                    Category = "Classrooms and Lecture Halls",
                    Location = "CEA",
                    Capacity = 30,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "AVR (Institute of Technology)",
                    Category = "Classrooms and Lecture Halls",
                    Location = "Institute of Technology",
                    Capacity = 30,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Classroom (Graduate School - With Aircon)",
                    Category = "Classrooms and Lecture Halls",
                    Location = "Graduate School",
                    Capacity = 30,
                    Amenity = "W/Aircon",
                    Guidelines = "NOT RENTABLE per PUP Revised Rental Matrix (Feb 12, 2025).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Classroom (Graduate School - Without Aircon)",
                    Category = "Classrooms and Lecture Halls",
                    Location = "Graduate School",
                    Capacity = 30,
                    Amenity = "w/o Aircon",
                    Guidelines = "NOT RENTABLE per PUP Revised Rental Matrix (Feb 12, 2025).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Conference Room GS 408-409",
                    Category = "Classrooms and Lecture Halls",
                    Location = "M.H. Del Pilar Campus",
                    Capacity = 30,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Lobby South Wing (Ground, 2nd, 3rd, 4th, 5th, 6th Floors)",
                    Category = "Classrooms and Lecture Halls",
                    Location = "Main Building",
                    Capacity = 50,
                    Amenity = "Open Area",
                    Guidelines = "Initial 4 hours FREE for PUP users; PHP 1,000.00 per succeeding extension hour (Transient Business applies). Limited to exhibits and activities that do not require a sound system; programs/activities that may disturb ongoing classes are not allowed.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "4th Floor Open Area (ESRC)",
                    Category = "Classrooms and Lecture Halls",
                    Location = "ESRC",
                    Capacity = 50,
                    Amenity = "Open Area",
                    Guidelines = "NOT RENTABLE per PUP Revised Rental Matrix (Feb 12, 2025).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },

                // =========================================================
                // 3. LABORATORIES AND RESEARCH CENTERS
                // =========================================================
                new Venue
                {
                    Name = "Speech Laboratory",
                    Category = "Laboratories and Research Centers",
                    Location = "South Wing, 6th Floor",
                    Capacity = 20,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "ICT Center-AVR Phase 1",
                    Category = "Laboratories and Research Centers",
                    Location = "NALLRC",
                    Capacity = 40,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "ICT Center-AVR Phase 2 (JDV)",
                    Category = "Laboratories and Research Centers",
                    Location = "NALLRC",
                    Capacity = 20,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "ICT Center Phase 1- Computer Laboratory 1",
                    Category = "Laboratories and Research Centers",
                    Location = "NALLRC",
                    Capacity = 50,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "ICT Center Phase 1- Computer Laboratory 2",
                    Category = "Laboratories and Research Centers",
                    Location = "NALLRC",
                    Capacity = 50,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "ICT Center Research Laboratory",
                    Category = "Laboratories and Research Centers",
                    Location = "NALLRC",
                    Capacity = 20,
                    Amenity = "W/Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },

                // =========================================================
                // 4. SPORTS FACILITIES
                // =========================================================
                new Venue
                {
                    Name = "Soccer/Baseball Field",
                    Category = "Sports Facilities",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 2000,
                    Amenity = "Open Area",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Track and Field/Oval",
                    Category = "Sports Facilities",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 2000,
                    Amenity = "Open Area",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Gymnasium (Without Aircon)",
                    Category = "Sports Facilities",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 800,
                    Amenity = "Covered w/o Aircon",
                    Guidelines = "Day/Night 4h initial + max 3h ext. PUP add-ons: PHP 350.00 ball rent, PHP 500.00 net rent, PHP 3,000.00 fixed utilities (on special event).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 4000m,
                    NightInitialFourHoursFee = 10000m,
                    NightExtensionHourlyRate = 5000m,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Gymnasium (With Aircon)",
                    Category = "Sports Facilities",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 800,
                    Amenity = "Covered w/ Aircon",
                    Guidelines = "Day/Night 4h initial + max 3h ext. PUP add-ons: PHP 350.00 ball rent, PHP 500.00 net rent, PHP 3,000.00 fixed utilities (on special event).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 6000m,
                    NightInitialFourHoursFee = 14000m,
                    NightExtensionHourlyRate = 7000m,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Swimming Pool",
                    Category = "Sports Facilities",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 1000,
                    Amenity = "Open Area",
                    Guidelines = "FREE initial 4 hours / PHP 2,000.00 per succeeding extension hour — max of 10 pax (swimmer) per rental block. Separate billing for utilities.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 2000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Tennis Court",
                    Category = "Sports Facilities",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 100,
                    Amenity = "Open Area",
                    Guidelines = "FREE initial 4 hours / PHP 2,000.00 per succeeding extension hour — max of 4 pax (players) per rental block. Separate billing for utilities.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 2000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Open Court-Basketball",
                    Category = "Sports Facilities",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 30,
                    Amenity = "Open Area",
                    Guidelines = "DO NOT EXIST ANYMORE per PUP Revised Rental Matrix (Feb 12, 2025).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Open Court-Volleyball",
                    Category = "Sports Facilities",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 30,
                    Amenity = "Open Area",
                    Guidelines = "DO NOT EXIST ANYMORE per PUP Revised Rental Matrix (Feb 12, 2025).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Fitness Gym",
                    Category = "Sports Facilities",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 20,
                    Amenity = "w/o Aircon",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "NDC Basketball Court",
                    Category = "Sports Facilities",
                    Location = "NDC/CEA",
                    Capacity = 150,
                    Amenity = "Covered Court",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },

                // =========================================================
                // 5. OUTDOOR SPACES
                // =========================================================
                new Venue
                {
                    Name = "Interfaith Chapel",
                    Category = "Outdoor Spaces",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 150,
                    Amenity = "Open Area",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Freedom Park (for University sponsored activities only)",
                    Category = "Outdoor Spaces",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 500,
                    Amenity = "Open Area",
                    Guidelines = "NOT RENTABLE (for University sponsored activities only) per PUP Revised Rental Matrix (Feb 12, 2025).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Open Area leading to Tahanan ng Alumni",
                    Category = "Outdoor Spaces",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 200,
                    Amenity = "Open Area",
                    Guidelines = "NOT RENTABLE per PUP Revised Rental Matrix (Feb 12, 2025).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Ampitheatre",
                    Category = "Outdoor Spaces",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 200,
                    Amenity = "Open Area",
                    Guidelines = standardRule,
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                }
            };
        }

        private static string HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(16);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                100_000,
                HashAlgorithmName.SHA256,
                32);

            return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        }
    }
}