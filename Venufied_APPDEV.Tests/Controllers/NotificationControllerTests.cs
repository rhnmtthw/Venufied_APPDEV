
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Controllers;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Xunit;
using Assert = Xunit.Assert;

namespace Venufied_APPDEV.Tests.Controllers
{
    public class NotificationsControllerTests
    {
        private readonly ApplicationDbContext _context;

        public NotificationsControllerTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
        }

        private NotificationsController CreateController(int? userId = 1)
        {
            // Arrange authenticated user
            var claims = new List<Claim>();

            if (userId.HasValue)
            {
                claims.Add(new Claim(
                    ClaimTypes.NameIdentifier,
                    userId.Value.ToString()));
            }

            var identity = new ClaimsIdentity(
                claims,
                "TestAuthentication");

            var principal = new ClaimsPrincipal(identity);

            var controller = new NotificationsController(_context)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = principal
                    }
                }
            };

            return controller;
        }

        private Notification CreateNotification(
            int userId,
            string title = "Test Notification",
            bool isRead = false)
        {
            return new Notification
            {
                UserAccountId = userId,
                Title = title,
                Message = "This is a test notification.",
                LinkUrl = "/Bookings",
                IsRead = isRead,
                CreatedAtUtc = DateTime.UtcNow
            };
        }

        private static JsonElement GetJsonElement(JsonResult result)
        {
            return JsonSerializer.SerializeToElement(result.Value);
        }

       
        [Fact]
        public async Task GetLatest_UserNotAuthenticated_ShouldReturnUnauthorized()
        {
            // Arrange
            var controller = CreateController(null);

            // Act
            var result = await controller.GetLatest();

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }


        [Fact]
        public async Task GetLatest_InvalidUserId_ShouldReturnUnauthorized()
        {
            // Arrange
            var controller = CreateController(null);

            controller.ControllerContext.HttpContext.User =
                new ClaimsPrincipal(
                    new ClaimsIdentity(
                        new[]
                        {
                            new Claim(
                                ClaimTypes.NameIdentifier,
                                "invalid-id")
                        },
                        "TestAuthentication"));

            // Act
            var result = await controller.GetLatest();

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }


        [Fact]
        public async Task GetLatest_ValidUser_ShouldReturnTheirNotifications()
        {
            // Arrange
            _context.Notifications.AddRange(
                CreateNotification(1, "Notification 1"),
                CreateNotification(1, "Notification 2"),
                CreateNotification(2, "Other User Notification")
            );

            await _context.SaveChangesAsync();

            var controller = CreateController(1);

            // Act
            var result = await controller.GetLatest();

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var response = GetJsonElement(jsonResult);

            Assert.Equal(2, response.GetProperty("unreadCount").GetInt32());

            var items = response.GetProperty("items");

            Assert.Equal(2, items.GetArrayLength());

            foreach (var item in items.EnumerateArray())
            {
                Assert.DoesNotContain(
                    "Other User Notification",
                    item.GetProperty("title").GetString());
            }
        }


        [Fact]
        public async Task GetLatest_ShouldReturnCorrectUnreadCount()
        {
            // Arrange
            _context.Notifications.AddRange(
                CreateNotification(1, "Unread 1", false),
                CreateNotification(1, "Unread 2", false),
                CreateNotification(1, "Read 1", true),
                CreateNotification(1, "Read 2", true)
            );

            await _context.SaveChangesAsync();

            var controller = CreateController(1);

            // Act
            var result = await controller.GetLatest();

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var response = GetJsonElement(jsonResult);

            Assert.Equal(2, response.GetProperty("unreadCount").GetInt32());
            Assert.Equal(4, response.GetProperty("items").GetArrayLength());
        }


        [Fact]
        public async Task GetLatest_NoNotifications_ShouldReturnEmptyItems()
        {
            // Arrange
            var controller = CreateController(1);

            // Act
            var result = await controller.GetLatest();

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var response = GetJsonElement(jsonResult);

            Assert.Equal(0, response.GetProperty("unreadCount").GetInt32());
            Assert.Empty(response.GetProperty("items").EnumerateArray());
        }


        [Fact]
        public async Task GetLatest_MoreThanTenNotifications_ShouldReturnOnlyTen()
        {
            // Arrange
            for (int i = 1; i <= 15; i++)
            {
                _context.Notifications.Add(
                    CreateNotification(1, $"Notification {i}"));
            }

            await _context.SaveChangesAsync();

            var controller = CreateController(1);

            // Act
            var result = await controller.GetLatest();

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var response = GetJsonElement(jsonResult);

            var items = response.GetProperty("items");

            Assert.Equal(10, items.GetArrayLength());
        }

        

        [Fact]
        public async Task MarkAsRead_UserNotAuthenticated_ShouldReturnUnauthorized()
        {
            // Arrange
            var controller = CreateController(null);

            // Act
            var result = await controller.MarkAsRead(1);

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }


        [Fact]
        public async Task MarkAsRead_NotificationNotFound_ShouldReturnNotFound()
        {
            // Arrange
            var controller = CreateController(1);

            // Act
            var result = await controller.MarkAsRead(999);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }


        [Fact]
        public async Task MarkAsRead_OtherUsersNotification_ShouldReturnNotFound()
        {
            // Arrange
            var notification = CreateNotification(2);

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            var controller = CreateController(1);

            // Act
            var result = await controller.MarkAsRead(notification.Id);

            // Assert
            Assert.IsType<NotFoundResult>(result);

            var savedNotification = await _context.Notifications
                .FindAsync(notification.Id);

            Assert.False(savedNotification!.IsRead);
        }


        [Fact]
        public async Task MarkAsRead_ValidNotification_ShouldMarkAsRead()
        {
            // Arrange
            var notification = CreateNotification(1, isRead: false);

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            var controller = CreateController(1);

            // Act
            var result = await controller.MarkAsRead(notification.Id);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);

            var savedNotification = await _context.Notifications
                .FindAsync(notification.Id);

            Assert.NotNull(savedNotification);
            Assert.True(savedNotification.IsRead);

            var response = JsonSerializer.SerializeToElement(okResult.Value);

            Assert.True(response.GetProperty("success").GetBoolean());
        }


        [Fact]
        public async Task MarkAsRead_AlreadyReadNotification_ShouldRemainRead()
        {
            // Arrange
            var notification = CreateNotification(1, isRead: true);

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            var controller = CreateController(1);

            // Act
            var result = await controller.MarkAsRead(notification.Id);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);

            Assert.NotNull(okResult);

            var savedNotification = await _context.Notifications
                .FindAsync(notification.Id);

            Assert.True(savedNotification!.IsRead);
        }



        [Fact]
        public async Task MarkAllAsRead_UserNotAuthenticated_ShouldReturnUnauthorized()
        {
            // Arrange
            var controller = CreateController(null);

            // Act
            var result = await controller.MarkAllAsRead();

            // Assert
            Assert.IsType<UnauthorizedResult>(result);
        }


        [Fact]
        public async Task MarkAllAsRead_ValidUser_ShouldMarkAllTheirNotificationsAsRead()
        {
            // Arrange
            _context.Notifications.AddRange(
                CreateNotification(1, "Notification 1", false),
                CreateNotification(1, "Notification 2", false),
                CreateNotification(1, "Notification 3", false),
                CreateNotification(1, "Notification 4", true),
                CreateNotification(2, "Other User Notification", false)
            );

            await _context.SaveChangesAsync();

            var controller = CreateController(1);

            // Act
            var result = await controller.MarkAllAsRead();

            // Assert
            Assert.IsType<OkObjectResult>(result);

            var userNotifications = await _context.Notifications
                .Where(n => n.UserAccountId == 1)
                .ToListAsync();

            Assert.All(
                userNotifications,
                notification => Assert.True(notification.IsRead));

            var otherUserNotification = await _context.Notifications
                .FirstAsync(n => n.UserAccountId == 2);

            Assert.False(otherUserNotification.IsRead);
        }


        [Fact]
        public async Task MarkAllAsRead_NoUnreadNotifications_ShouldReturnSuccess()
        {
            // Arrange
            _context.Notifications.AddRange(
                CreateNotification(1, "Read 1", true),
                CreateNotification(1, "Read 2", true)
            );

            await _context.SaveChangesAsync();

            var controller = CreateController(1);

            // Act
            var result = await controller.MarkAllAsRead();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);

            var response = JsonSerializer.SerializeToElement(okResult.Value);

            Assert.True(response.GetProperty("success").GetBoolean());

            var notifications = await _context.Notifications
                .Where(n => n.UserAccountId == 1)
                .ToListAsync();

            Assert.All(
                notifications,
                notification => Assert.True(notification.IsRead));
        }


        [Fact]
        public async Task MarkAllAsRead_ShouldNotAffectOtherUsersNotifications()
        {
            // Arrange
            _context.Notifications.AddRange(
                CreateNotification(1, "User 1 Notification", false),
                CreateNotification(2, "User 2 Notification", false)
            );

            await _context.SaveChangesAsync();

            var controller = CreateController(1);

            // Act
            var result = await controller.MarkAllAsRead();

            // Assert
            Assert.IsType<OkObjectResult>(result);

            var user2Notification = await _context.Notifications
                .FirstAsync(n => n.UserAccountId == 2);

            Assert.False(user2Notification.IsRead);
        }
    }
}
