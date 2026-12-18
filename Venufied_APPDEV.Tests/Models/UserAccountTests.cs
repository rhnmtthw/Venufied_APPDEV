
using System;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using NUnit.Framework;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Tests
{
    public class UserAccountTests
    {
        private IList<ValidationResult> ValidateModel(
            UserAccount account)
        {
            var results = new List<ValidationResult>();

            var context = new ValidationContext(account);

            Validator.TryValidateObject(
                account,
                context,
                results,
                validateAllProperties: true
            );

            return results;
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-001: Test UserAccount object creation
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void UserAccount_ShouldCreateSuccessfully()
        {
            // Arrange
            var account = new UserAccount();

            // Act
            var result = account;

            // Assert
            Assert.That(result, Is.Not.Null);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-002: Test valid IdNumber
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void IdNumber_ShouldAcceptValidValue()
        {
            // Arrange
            var account = new UserAccount
            {
                IdNumber = "2026-001"
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("IdNumber")), Is.False);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-003: Test IdNumber exceeding 50 characters
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void IdNumber_ShouldRejectMoreThan50Characters()
        {
            // Arrange
            var account = new UserAccount
            {
                IdNumber = new string('A', 51)
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("IdNumber")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-004: Test valid FullName
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void FullName_ShouldAcceptValidValue()
        {
            // Arrange
            var account = new UserAccount
            {
                FullName = "Juan Dela Cruz"
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("FullName")), Is.False);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-005: Test FullName exceeding 150 characters
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void FullName_ShouldRejectMoreThan150Characters()
        {
            // Arrange
            var account = new UserAccount
            {
                FullName = new string('A', 151)
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("FullName")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-006: Test valid Email
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void Email_ShouldAcceptValidEmail()
        {
            // Arrange
            var account = new UserAccount
            {
                Email = "student@example.com"
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("Email")), Is.False);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-007: Test invalid Email
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void Email_ShouldRejectInvalidEmail()
        {
            // Arrange
            var account = new UserAccount
            {
                Email = "invalid-email"
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("Email")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-008: Test Email exceeding 150 characters
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void Email_ShouldRejectMoreThan150Characters()
        {
            // Arrange
            var account = new UserAccount
            {
                Email = new string('a', 145) + "@test.com"
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("Email")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-009: Test required IdNumber
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void IdNumber_ShouldNotBeEmpty()
        {
            // Arrange
            var account = new UserAccount
            {
                IdNumber = ""
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("IdNumber")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-010: Test required FullName
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void FullName_ShouldNotBeEmpty()
        {
            // Arrange
            var account = new UserAccount
            {
                FullName = ""
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("FullName")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-011: Test required Email
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void Email_ShouldNotBeEmpty()
        {
            // Arrange
            var account = new UserAccount
            {
                Email = ""
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("Email")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-012: Test required PasswordHash
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void PasswordHash_ShouldNotBeEmpty()
        {
            // Arrange
            var account = new UserAccount
            {
                PasswordHash = ""
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("PasswordHash")), Is.True);
        }

<<<<<<< HEAD
        [Theory]
        [InlineData(UserRole.Student)]
        [InlineData(UserRole.EmployeeFaculty)]
        [InlineData(UserRole.Admin)]
=======
        // UA-013: Test valid UserRole values
        [TestCase(UserRole.Student)]
        [TestCase(UserRole.EmployeeFaculty)]
        [TestCase(UserRole.Admin)]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void Role_ShouldAcceptValidRoles(UserRole role)
        {
            // Arrange
            var account = new UserAccount();

            // Act
            account.Role = role;

            // Assert
            Assert.That(account.Role, Is.EqualTo(role));
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-014: Test OrgOrPosition maximum length
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void OrgOrPosition_ShouldRejectMoreThan150Characters()
        {
            // Arrange
            var account = new UserAccount
            {
                OrgOrPosition = new string('A', 151)
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("OrgOrPosition")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-015: Test DepartmentOrOffice maximum length
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void DepartmentOrOffice_ShouldRejectMoreThan150Characters()
        {
            // Arrange
            var account = new UserAccount
            {
                DepartmentOrOffice = new string('A', 151)
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("DepartmentOrOffice")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-016: Test AdminInviteTokenUsed maximum length
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void AdminInviteTokenUsed_ShouldRejectMoreThan100Characters()
        {
            // Arrange
            var account = new UserAccount
            {
                AdminInviteTokenUsed = new string('A', 101)
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("AdminInviteTokenUsed")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-017: Test EmailOtpCode maximum length
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void EmailOtpCode_ShouldRejectMoreThan6Characters()
        {
            // Arrange
            var account = new UserAccount
            {
                EmailOtpCode = "1234567"
            };

            // Act
            var result = ValidateModel(account);

            // Assert
            Assert.That(result.Any(x => x.MemberNames.Contains("EmailOtpCode")), Is.True);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-018: Test default IsEmailVerified
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void IsEmailVerified_ShouldDefaultToFalse()
        {
            // Arrange
            var account = new UserAccount();

            // Act
            var result = account.IsEmailVerified;

            // Assert
            Assert.That(result, Is.False);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-019: Test Bookings initialization
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void Bookings_ShouldInitializeAsEmptyCollection()
        {
            // Arrange
            var account = new UserAccount();

            // Act
            var result = account.Bookings;

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.Empty);
        }

<<<<<<< HEAD
        [Fact]
=======
        // UA-020: Test CreatedAtUtc initialization
        [Test]
>>>>>>> 47af60031fba919e804ca4da17a4a55b494112a2
        public void CreatedAtUtc_ShouldInitializeWithUtcTime()
        {
            // Arrange
            var beforeCreation = DateTime.UtcNow;

            // Act
            var account = new UserAccount();

            var afterCreation = DateTime.UtcNow;

            // Assert
            Assert.That(account.CreatedAtUtc, Is.InRange(beforeCreation, afterCreation));

            Assert.That(account.CreatedAtUtc.Kind, Is.EqualTo(DateTimeKind.Utc));
        }
    }
}
