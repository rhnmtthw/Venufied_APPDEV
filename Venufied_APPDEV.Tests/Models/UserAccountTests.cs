
using System;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Xunit;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Tests
{
    public class UserAccountTests
    {
        // Helper method for validating the model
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

        // UA-001: Test UserAccount object creation
        [Fact]
        public void UserAccount_ShouldCreateSuccessfully()
        {
            // Arrange
            var account = new UserAccount();

            // Act
            var result = account;

            // Assert
            Xunit.Assert.NotNull(result);
        }

        // UA-002: Test valid IdNumber
        [Fact]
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
            Xunit.Assert.DoesNotContain(result,
                x => x.MemberNames.Contains("IdNumber"));
        }

        // UA-003: Test IdNumber exceeding 50 characters
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("IdNumber"));
        }

        // UA-004: Test valid FullName
        [Fact]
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
            Xunit.Assert.DoesNotContain(result,
                x => x.MemberNames.Contains("FullName"));
        }

        // UA-005: Test FullName exceeding 150 characters
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("FullName"));
        }

        // UA-006: Test valid Email
        [Fact]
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
            Xunit.Assert.DoesNotContain(result,
                x => x.MemberNames.Contains("Email"));
        }

        // UA-007: Test invalid Email
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("Email"));
        }

        // UA-008: Test Email exceeding 150 characters
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("Email"));
        }

        // UA-009: Test required IdNumber
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("IdNumber"));
        }

        // UA-010: Test required FullName
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("FullName"));
        }

        // UA-011: Test required Email
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("Email"));
        }

        // UA-012: Test required PasswordHash
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("PasswordHash"));
        }

        // UA-013: Test valid UserRole values
        [Theory]
        [InlineData(UserRole.Student)]
        [InlineData(UserRole.EmployeeFaculty)]
        [InlineData(UserRole.Admin)]
        public void Role_ShouldAcceptValidRoles(UserRole role)
        {
            // Arrange
            var account = new UserAccount();

            // Act
            account.Role = role;

            // Assert
            Xunit.Assert.Equal(role, account.Role);
        }

        // UA-014: Test OrgOrPosition maximum length
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("OrgOrPosition"));
        }

        // UA-015: Test DepartmentOrOffice maximum length
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("DepartmentOrOffice"));
        }

        // UA-016: Test AdminInviteTokenUsed maximum length
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("AdminInviteTokenUsed"));
        }

        // UA-017: Test EmailOtpCode maximum length
        [Fact]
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
            Xunit.Assert.Contains(result,
                x => x.MemberNames.Contains("EmailOtpCode"));
        }

        // UA-018: Test default IsEmailVerified
        [Fact]
        public void IsEmailVerified_ShouldDefaultToFalse()
        {
            // Arrange
            var account = new UserAccount();

            // Act
            var result = account.IsEmailVerified;

            // Assert
            Xunit.Assert.False(result);
        }

        // UA-019: Test Bookings initialization
        [Fact]
        public void Bookings_ShouldInitializeAsEmptyCollection()
        {
            // Arrange
            var account = new UserAccount();

            // Act
            var result = account.Bookings;

            // Assert
            Xunit.Assert.NotNull(result);
            Xunit.Assert.Empty(result);
        }

        // UA-020: Test CreatedAtUtc initialization
        [Fact]
        public void CreatedAtUtc_ShouldInitializeWithUtcTime()
        {
            // Arrange
            var beforeCreation = DateTime.UtcNow;

            // Act
            var account = new UserAccount();

            var afterCreation = DateTime.UtcNow;

            // Assert
            Xunit.Assert.InRange(
                account.CreatedAtUtc,
                beforeCreation,
                afterCreation
            );

            Xunit.Assert.Equal(
                DateTimeKind.Utc,
                account.CreatedAtUtc.Kind
            );
        }
    }
}
