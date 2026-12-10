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

            foreach (var venue in GetDefaultVenues())
            {
                bool exists = await context.Venues.AnyAsync(v => v.Name == venue.Name);
                if (!exists)
                {
                    context.Venues.Add(venue);
                }
            }

            await context.SaveChangesAsync();
        }

        private static List<Venue> GetDefaultVenues()
        {
            var now = DateTime.UtcNow;

            return new List<Venue>
            {
                new Venue
                {
                    Name = "Bulwagang Balagtas",
                    Category = "Auditorium / Conference Hall",
                    Location = "NALLRC, M.H. Del Pilar Campus",
                    Capacity = 800,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block (8:00 AM-5:00 PM day); max 3-hour extension. Separate utility billing.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "PUP Theatre / Tanghalan ng PUP",
                    Category = "Auditorium / Conference Hall",
                    Location = "M.H. Del Pilar Campus",
                    Capacity = 300,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Night rental available for special events (8:00 PM-12:00 MN).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = 4000m,
                    NightExtensionHourlyRate = 5000m,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Claro M. Recto Hall",
                    Category = "Auditorium / Conference Hall",
                    Location = "A. Mabini Campus",
                    Capacity = 250,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block (8:00 AM-5:00 PM); max 3-hour extension. Separate utility billing.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 800m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Ninoy Aquino Library and Learning Resources Center (NALLRC) Audio-Visual Room",
                    Category = "Auditorium / Conference Hall",
                    Location = "NALLRC, M.H. Del Pilar Campus",
                    Capacity = 150,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Requires prior endorsement and separate utility billing.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 600m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "COC Auditorium",
                    Category = "Auditorium / Conference Hall",
                    Location = "College of Communication, M.H. Del Pilar Campus",
                    Capacity = 200,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Separate utility billing.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 700m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "HAS AVR / Lecture Hall",
                    Category = "Auditorium / Conference Hall",
                    Location = "College of Arts and Sciences / Academic Building",
                    Capacity = 120,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Separate utility billing.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 500m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },

                // Sports Facilities
                new Venue
                {
                    Name = "Gymnasium (Without Aircon)",
                    Category = "Sports Facility",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 2000,
                    Amenity = "Without Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Fixed special-event utility fee applies separately.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1000m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Gymnasium (With Aircon)",
                    Category = "Sports Facility",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 2000,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Night rental available for approved special events (8:00 PM-12:00 MN).",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 1500m,
                    NightInitialFourHoursFee = 4000m,
                    NightExtensionHourlyRate = 5000m,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "University Swimming Pool",
                    Category = "Sports Facility",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 150,
                    Amenity = "Open Area",
                    Guidelines = "4-hour initial block; max 3-hour extension. Safety marshals and lifeguard clearance required.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 500m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Tennis Court",
                    Category = "Sports Facility",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 80,
                    Amenity = "Open Area",
                    Guidelines = "4-hour initial block; max 3-hour extension. Appropriate athletic footwear required.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 300m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Basketball / Volleyball Outdoor Court",
                    Category = "Sports Facility",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 200,
                    Amenity = "Open Area",
                    Guidelines = "4-hour initial block; max 3-hour extension. Subject to varsity and PE class schedules.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 300m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },

                // Classrooms & Seminar Rooms
                new Venue
                {
                    Name = "Standard Lecture Classroom (With Aircon)",
                    Category = "Classroom",
                    Location = "Main / Academic Buildings",
                    Capacity = 50,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Keep chairs arranged and lights/AC off after use.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 250m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Standard Lecture Classroom (Without Aircon)",
                    Category = "Classroom",
                    Location = "Main / Academic Buildings",
                    Capacity = 50,
                    Amenity = "Without Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Subject to academic class availability.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 150m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Seminar / Conference Room A",
                    Category = "Classroom",
                    Location = "A. Mabini Campus",
                    Capacity = 60,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Separate utility billing.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 350m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Seminar / Conference Room B",
                    Category = "Classroom",
                    Location = "A. Mabini Campus",
                    Capacity = 40,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Separate utility billing.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 300m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Graduate School Function Hall",
                    Category = "Classroom",
                    Location = "A. Mabini Campus",
                    Capacity = 100,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Separate utility billing.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 500m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },

                // Laboratories
                new Venue
                {
                    Name = "Computer Laboratory 1",
                    Category = "Lab",
                    Location = "Academic Building",
                    Capacity = 45,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Lab technician supervision and separate utility billing required.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 500m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Computer Laboratory 2",
                    Category = "Lab",
                    Location = "Academic Building",
                    Capacity = 45,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Lab technician supervision and separate utility billing required.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 500m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Science / Chemistry Laboratory",
                    Category = "Lab",
                    Location = "Science Building",
                    Capacity = 40,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Safety protocols and separate utility billing apply.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 500m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Engineering / Electronics Laboratory",
                    Category = "Lab",
                    Location = "Engineering Building",
                    Capacity = 40,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. Equipment checklist required before and after use.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 500m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Speech / Media Production Studio",
                    Category = "Lab",
                    Location = "College of Communication",
                    Capacity = 35,
                    Amenity = "With Aircon",
                    Guidelines = "4-hour initial block; max 3-hour extension. No food or drinks inside studio.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 450m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },

                // Outdoor Spaces & Non-Rentable Areas
                new Venue
                {
                    Name = "Linear Park / Promenade",
                    Category = "Outdoor Space",
                    Location = "M.H. Del Pilar Campus",
                    Capacity = 300,
                    Amenity = "Open Area",
                    Guidelines = "4-hour initial block; max 3-hour extension. Clean-up and waste disposal mandatory.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 400m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Amphitheater / Open Quadrangle",
                    Category = "Outdoor Space",
                    Location = "A. Mabini Campus",
                    Capacity = 600,
                    Amenity = "Open Area",
                    Guidelines = "4-hour initial block; max 3-hour extension. Noise and crowd-control guidelines apply.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 500m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = true,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Freedom Park",
                    Category = "Outdoor Space",
                    Location = "Vicinity of Mabini Campus",
                    Capacity = 500,
                    Amenity = "Open Area",
                    Guidelines = "Marked Not Rentable for regular bookings per PUP Revised Rental Matrix.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Main Campus Grounds / Restricted Area",
                    Category = "Outdoor Space",
                    Location = "A. Mabini Campus",
                    Capacity = 400,
                    Amenity = "Open Area",
                    Guidelines = "Marked Not Rentable for standard bookings; requires special FAMO / university clearance.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
                    UpdatedAtUtc = now
                },
                new Venue
                {
                    Name = "Covered Walk / Under-Maintenance Space",
                    Category = "Outdoor Space",
                    Location = "Campus Grounds",
                    Capacity = 100,
                    Amenity = "Without Aircon",
                    Guidelines = "Currently marked Not Rentable.",
                    DayInitialFourHoursFee = 0m,
                    DayExtensionHourlyRate = 0m,
                    NightInitialFourHoursFee = null,
                    NightExtensionHourlyRate = null,
                    IsRentable = false,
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