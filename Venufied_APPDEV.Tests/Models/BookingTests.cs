
using NUnit.Framework;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Tests.Models
{
    [TestFixture]
    public class BookingTests
    {
        // Helper method for validating Booking objects
        private static IList<ValidationResult> ValidateBooking(
            Booking booking)
        {
            var results = new List<ValidationResult>();

            var context = new ValidationContext(booking);

            Validator.TryValidateObject(
                booking,
                context,
                results,
                validateAllProperties: true
            );

            return results;
        }

        private static Booking CreateValidBooking()
        {
            return new Booking
            {
                UserAccountId = 1,
                VenueId = 1,

                RequestingPartyOrOrg = "Computer Science Organization",
                PersonInCharge = "Juan Dela Cruz",
                Position = "President",
                ContactNumber = "09123456789",

                NatureOfActivity = NatureOfActivity.AcademicRequirement,

                EventTitle = "Programming Seminar",
                Purpose = "Educational seminar for students",

                StartDateTime = new DateTime(2026, 12, 20, 9, 0, 0),
                EndDateTime = new DateTime(2026, 12, 20, 17, 0, 0),

                ExpectedAttendees = 100,

                EndorserOrAdviserName = "Prof. Santos",
                EndorsementPdfPath = "uploads/endorsement.pdf",

                EstimatedVenueRentalFee = 5000m,
                AssessedEnergyFee = 1000m,
                FinalTotalFee = 6000m,

                IsVenueRentalWaived = false,
                IsEnergyFeeWaived = false,

                HasScheduleConflictWarning = false,
                HasCapacityWarning = false,

                Status = BookingStatus.Pending,

                FamoRemarks = "For approval"
            };
        }

        [Test]
        public void Booking_ValidInformation_PassesValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(results, Is.Empty);
        }

        [Test]
        public void Booking_MissingRequestingParty_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.RequestingPartyOrOrg = "";

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.RequestingPartyOrOrg))),
                Is.True
            );
        }

        [Test]
        public void Booking_MissingPersonInCharge_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.PersonInCharge = "";

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.PersonInCharge))),
                Is.True
            );
        }

        [Test]
        public void Booking_MissingEventTitle_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.EventTitle = "";

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.EventTitle))),
                Is.True
            );
        }

        [Test]
        public void Booking_MissingPurpose_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.Purpose = "";

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.Purpose))),
                Is.True
            );
        }

        [Test]
        public void Booking_ZeroAttendees_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.ExpectedAttendees = 0;

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.ExpectedAttendees))),
                Is.True
            );
        }

        [Test]
        public void Booking_ExceedsMaximumAttendees_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.ExpectedAttendees = 50001;

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.ExpectedAttendees))),
                Is.True
            );
        }

        [Test]
        public void Booking_NegativeRentalFee_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.EstimatedVenueRentalFee = -100m;

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.EstimatedVenueRentalFee))),
                Is.True
            );
        }

        [Test]
        public void Booking_RentalFeeExceedsMaximum_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.EstimatedVenueRentalFee = 1000001m;

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.EstimatedVenueRentalFee))),
                Is.True
            );
        }

        [Test]
        public void Booking_NegativeEnergyFee_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.AssessedEnergyFee = -100m;

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.AssessedEnergyFee))),
                Is.True
            );
        }

        [Test]
        public void Booking_NegativeFinalTotalFee_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.FinalTotalFee = -500m;

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.FinalTotalFee))),
                Is.True
            );
        }

        [Test]
        public void Booking_EventTitleExceedsMaximumLength_FailsValidation()
        {
            // ARRANGE
            var booking = CreateValidBooking();
            booking.EventTitle = new string('A', 151);

            // ACT
            var results = ValidateBooking(booking);

            // ASSERT
            Assert.That(
                results.Any(r => r.MemberNames.Contains(
                    nameof(Booking.EventTitle))),
                Is.True
            );
        }

        [Test]
        public void Booking_NewBooking_DefaultStatusIsPending()
        {
            // ARRANGE
            var booking = new Booking();

            // ACT
            var actualStatus = booking.Status;

            // ASSERT
            Assert.That(actualStatus, Is.EqualTo(BookingStatus.Pending));
        }
    }
}
