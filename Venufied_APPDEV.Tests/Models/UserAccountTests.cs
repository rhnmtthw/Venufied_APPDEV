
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
