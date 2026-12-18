
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Xunit;
using Assert = Xunit.Assert;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Tests.Models
{
    public class NotificationTests
    {
        private IList<ValidationResult> ValidateModel(Notification notification)
        {
            var validationResults = new List<ValidationResult>();

            var validationContext = new ValidationContext(notification);

            Validator.TryValidateObject(
                notification,
                validationContext,
                validationResults,
                validateAllProperties: true
            );

            return validationResults;
        }

        [Fact]
        public void Notification_DefaultValues_ShouldBeCorrect()
        {
            // Arrange
            var notification = new Notification();

            // Act
            var id = notification.Id;
            var userAccountId = notification.UserAccountId;
            var title = notification.Title;
            var message = notification.Message;
            var linkUrl = notification.LinkUrl;
            var isRead = notification.IsRead;
            var createdAtUtc = notification.CreatedAtUtc;

            // Assert
            Assert.Equal(0, id);
            Assert.Equal(0, userAccountId);
            Assert.Equal(string.Empty, title);
            Assert.Equal(string.Empty, message);
            Assert.Null(linkUrl);
            Assert.False(isRead);
            Assert.InRange(
                createdAtUtc,
                DateTime.UtcNow.AddSeconds(-5),
                DateTime.UtcNow.AddSeconds(5)
            );
        }

        [Fact]
        public void Notification_Properties_ShouldBeAssignedCorrectly()
        {
            // Arrange
            var expectedCreatedAt = new DateTime(
                2026, 12, 18, 10, 0, 0, DateTimeKind.Utc
            );

            var notification = new Notification
            {
                Id = 1,
                UserAccountId = 10,
                Title = "Booking Confirmed",
                Message = "Your booking has been confirmed.",
                LinkUrl = "/Bookings/Details/1",
                IsRead = true,
                CreatedAtUtc = expectedCreatedAt
            };

            // Act
            var id = notification.Id;
            var userAccountId = notification.UserAccountId;
            var title = notification.Title;
            var message = notification.Message;
            var linkUrl = notification.LinkUrl;
            var isRead = notification.IsRead;
            var createdAtUtc = notification.CreatedAtUtc;

            // Assert
            Assert.Equal(1, id);
            Assert.Equal(10, userAccountId);
            Assert.Equal("Booking Confirmed", title);
            Assert.Equal("Your booking has been confirmed.", message);
            Assert.Equal("/Bookings/Details/1", linkUrl);
            Assert.True(isRead);
            Assert.Equal(expectedCreatedAt, createdAtUtc);
        }

        [Fact]
        public void Notification_UserAccount_ShouldAcceptValidObject()
        {
            // Arrange
            var userAccount = new UserAccount();

            var notification = new Notification
            {
                UserAccount = userAccount
            };

            // Act
            var result = notification.UserAccount;

            // Assert
            Assert.NotNull(result);
            Assert.Same(userAccount, result);
        }

        [Fact]
        public void Notification_TitleIsEmpty_ShouldFailValidation()
        {
            // Arrange
            var notification = new Notification
            {
                UserAccountId = 1,
                Title = "",
                Message = "Your booking has been confirmed."
            };

            // Act
            var results = ValidateModel(notification);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(Notification.Title))
            );
        }

        [Fact]
        public void Notification_MessageIsEmpty_ShouldFailValidation()
        {
            // Arrange
            var notification = new Notification
            {
                UserAccountId = 1,
                Title = "Booking Confirmed",
                Message = ""
            };

            // Act
            var results = ValidateModel(notification);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(Notification.Message))
            );
        }

        [Fact]
        public void Notification_TitleExceeds120Characters_ShouldFailValidation()
        {
            // Arrange
            var notification = new Notification
            {
                UserAccountId = 1,
                Title = new string('A', 121),
                Message = "Valid message"
            };

            // Act
            var results = ValidateModel(notification);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(Notification.Title))
            );
        }

        [Fact]
        public void Notification_MessageExceeds500Characters_ShouldFailValidation()
        {
            // Arrange
            var notification = new Notification
            {
                UserAccountId = 1,
                Title = "Valid Title",
                Message = new string('A', 501)
            };

            // Act
            var results = ValidateModel(notification);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(Notification.Message))
            );
        }

        [Fact]
        public void Notification_LinkUrlExceeds300Characters_ShouldFailValidation()
        {
            // Arrange
            var notification = new Notification
            {
                UserAccountId = 1,
                Title = "Valid Title",
                Message = "Valid Message",
                LinkUrl = new string('A', 301)
            };

            // Act
            var results = ValidateModel(notification);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(Notification.LinkUrl))
            );
        }

        [Fact]
        public void Notification_ValidData_ShouldPassValidation()
        {
            // Arrange
            var notification = new Notification
            {
                Id = 1,
                UserAccountId = 10,
                Title = "Booking Confirmed",
                Message = "Your booking has been confirmed.",
                LinkUrl = "/Bookings/Details/1",
                IsRead = false
            };

            // Act
            var results = ValidateModel(notification);

            // Assert
            Assert.Empty(results);
        }

        [Fact]
        public void Notification_TitleAt120Characters_ShouldPassValidation()
        {
            // Arrange
            var notification = new Notification
            {
                UserAccountId = 1,
                Title = new string('A', 120),
                Message = "Valid message"
            };

            // Act
            var results = ValidateModel(notification);

            // Assert
            Assert.Empty(results);
        }

        [Fact]
        public void Notification_MessageAt500Characters_ShouldPassValidation()
        {
            // Arrange
            var notification = new Notification
            {
                UserAccountId = 1,
                Title = "Valid Title",
                Message = new string('A', 500)
            };

            // Act
            var results = ValidateModel(notification);

            // Assert
            Assert.Empty(results);
        }

        [Fact]
        public void Notification_LinkUrlAt300Characters_ShouldPassValidation()
        {
            // Arrange
            var notification = new Notification
            {
                UserAccountId = 1,
                Title = "Valid Title",
                Message = "Valid Message",
                LinkUrl = new string('A', 300)
            };

            // Act
            var results = ValidateModel(notification);

            // Assert
            Assert.Empty(results);
        }

        [Fact]
        public void Notification_LinkUrlIsNull_ShouldPassValidation()
        {
            // Arrange
            var notification = new Notification
            {
                UserAccountId = 1,
                Title = "Booking Confirmed",
                Message = "Your booking has been confirmed.",
                LinkUrl = null
            };

            // Act
            var results = ValidateModel(notification);

            // Assert
            Assert.Empty(results);
        }
    }
}
