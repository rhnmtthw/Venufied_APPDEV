
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using NUnit.Framework;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Tests.Models
{
    [TestFixture]
    public class VenueTests
    {
        // Helper method to validate the Venue model.
        private List<ValidationResult> ValidateVenue(Venue venue)
        {
            var results = new List<ValidationResult>();
            var context = new ValidationContext(venue);

            Validator.TryValidateObject(
                venue,
                context,
                results,
                validateAllProperties: true
            );

            return results;
        }

        // Creates a valid Venue object for testing.
        private Venue CreateValidVenue()
        {
            return new Venue
            {
                Name = "Computer Laboratory",
                Category = "Laboratory",
                Location = "Main Building, Room 101",
                Capacity = 40,
                Amenity = "Computers, Projector, Air Conditioning",
                Guidelines = "Maintain cleanliness and handle equipment properly.",
                DayInitialFourHoursFee = 1000m,
                DayExtensionHourlyRate = 200m,
                NightInitialFourHoursFee = 1500m,
                NightExtensionHourlyRate = 300m,
                IsRentable = true
            };
        }

        // VT001: Valid venue should pass validation.
        [Test]
        public void VT001_ValidVenue_PassesValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(results, Is.Empty);
        }

        // VT002: Venue name is required.
        [Test]
        public void VT002_EmptyVenueName_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.Name = "";

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.Name))),
                Is.True
            );
        }

        // VT003: Venue category is required.
        [Test]
        public void VT003_EmptyCategory_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.Category = "";

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.Category))),
                Is.True
            );
        }

        // VT004: Venue location is required.
        [Test]
        public void VT004_EmptyLocation_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.Location = "";

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.Location))),
                Is.True
            );
        }

        // VT005: Venue name must not exceed 120 characters.
        [Test]
        public void VT005_VenueNameExceeds120Characters_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.Name = new string('A', 121);

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.Name))),
                Is.True
            );
        }

        // VT006: Capacity must be at least 1.
        [Test]
        public void VT006_ZeroCapacity_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.Capacity = 0;

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.Capacity))),
                Is.True
            );
        }

        // VT007: Capacity must not exceed 50,000.
        [Test]
        public void VT007_CapacityExceeds50000_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.Capacity = 50001;

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.Capacity))),
                Is.True
            );
        }

        // VT008: Capacity of 1 is valid.
        [Test]
        public void VT008_MinimumCapacity_PassesValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.Capacity = 1;

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(results, Is.Empty);
        }

        // VT009: Capacity of 50,000 is valid.
        [Test]
        public void VT009_MaximumCapacity_PassesValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.Capacity = 50000;

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(results, Is.Empty);
        }

        // VT010: Amenity must not exceed 100 characters.
        [Test]
        public void VT010_AmenityExceeds100Characters_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.Amenity = new string('A', 101);

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.Amenity))),
                Is.True
            );
        }

        // VT011: Guidelines must not exceed 500 characters.
        [Test]
        public void VT011_GuidelinesExceed500Characters_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.Guidelines = new string('A', 501);

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.Guidelines))),
                Is.True
            );
        }

        // VT012: Negative day initial fee is invalid.
        [Test]
        public void VT012_NegativeDayInitialFee_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.DayInitialFourHoursFee = -1m;

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.DayInitialFourHoursFee))),
                Is.True
            );
        }

        // VT013: Day extension rate above 1,000,000 is invalid.
        [Test]
        public void VT013_DayExtensionRateExceedsMaximum_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.DayExtensionHourlyRate = 1000001m;

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.DayExtensionHourlyRate))),
                Is.True
            );
        }

        // VT014: Negative night initial fee is invalid.
        [Test]
        public void VT014_NegativeNightInitialFee_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.NightInitialFourHoursFee = -1m;

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.NightInitialFourHoursFee))),
                Is.True
            );
        }

        // VT015: Night extension rate above 1,000,000 is invalid.
        [Test]
        public void VT015_NightExtensionRateExceedsMaximum_FailsValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.NightExtensionHourlyRate = 1000001m;

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(nameof(Venue.NightExtensionHourlyRate))),
                Is.True
            );
        }

        // VT016: Null optional night fees should pass validation.
        [Test]
        public void VT016_NullNightFees_PassesValidation()
        {
            // ARRANGE
            var venue = CreateValidVenue();
            venue.NightInitialFourHoursFee = null;
            venue.NightExtensionHourlyRate = null;

            // ACT
            var results = ValidateVenue(venue);

            // ASSERT
            Assert.That(results, Is.Empty);
        }

        // VT017: IsRentable should default to true.
        [Test]
        public void VT017_NewVenue_DefaultIsRentableIsTrue()
        {
            // ARRANGE
            var venue = new Venue();

            // ACT
            var actual = venue.IsRentable;

            // ASSERT
            Assert.That(actual, Is.True);
        }

        // VT018: Bookings should default to an empty collection.
        [Test]
        public void VT018_NewVenue_BookingsCollectionIsEmpty()
        {
            // ARRANGE
            var venue = new Venue();

            // ACT
            var actual = venue.Bookings;

            // ASSERT
            Assert.That(actual, Is.Not.Null);
            Assert.That(actual, Is.Empty);
        }

        // VT019: UpdatedAtUtc should be initialized to current UTC time.
        [Test]
        public void VT019_NewVenue_UpdatedAtUtcIsCurrentUtcTime()
        {
            // ARRANGE
            var beforeCreation = DateTime.UtcNow;

            // ACT
            var venue = new Venue();

            var afterCreation = DateTime.UtcNow;

            // ASSERT
            Assert.That(
                venue.UpdatedAtUtc,
                Is.InRange(beforeCreation, afterCreation)
            );
        }
    }
}
