
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Venufied_APPDEV.Controllers;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Venufied_APPDEV.Services;
using Xunit;
using Assert = Xunit.Assert;

namespace Venufied_APPDEV.Tests.Controllers
{
    public class ChatControllerTests
    {
        private readonly ApplicationDbContext _context;

        public ChatControllerTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
        }

        private ChatController CreateController(
            string? apiKey = "test-api-key",
            string model = "gemini-3.5-flash-lite")
        {
            var settings = new Dictionary<string, string?>
            {
                ["GeminiSettings:ApiKey"] = apiKey,
                ["GeminiSettings:Model"] = model
            };

            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();

            var chatService = new Mock<IChatService>();
            chatService
                .Setup(s => s.AskAsync(It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ChatAskResult { Reply = "Test reply" });

            return new ChatController(chatService.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext()
                }
            };
        }


        [Fact]
        public async Task Ask_NullRequest_ShouldReturnValidationMessage()
        {
            // Arrange
            var controller = CreateController();

            // Act
            var result = await controller.Ask(null, CancellationToken.None);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal(
                "Please type a question first so I can help you with PUP venues or schedules!",
                reply);
        }


        [Fact]
        public async Task Ask_EmptyMessage_ShouldReturnValidationMessage()
        {
            // Arrange
            var controller = CreateController();
            var request = new ChatAskRequest
            {
                Message = ""
            };

            // Act
            var result = await controller.Ask(request, CancellationToken.None);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal(
                "Please type a question first so I can help you with PUP venues or schedules!",
                reply);
        }


        [Fact]
        public async Task Ask_WhitespaceMessage_ShouldReturnValidationMessage()
        {
            // Arrange
            var controller = CreateController();
            var request = new ChatAskRequest
            {
                Message = "   "
            };

            // Act
            var result = await controller.Ask(request, CancellationToken.None);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal(
                "Please type a question first so I can help you with PUP venues or schedules!",
                reply);
        }


    }
}
