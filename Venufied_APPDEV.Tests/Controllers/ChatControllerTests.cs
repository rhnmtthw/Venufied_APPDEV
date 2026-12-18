
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Venufied_APPDEV.Controllers;
using Venufied_APPDEV.Data;
using Xunit;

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
            string model = "gemini-3.5-flash-lite",
            HttpMessageHandler? handler = null)
        {
            var settings = new Dictionary<string, string?>
            {
                ["GeminiSettings:ApiKey"] = apiKey,
                ["GeminiSettings:Model"] = model
            };

            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();

            var client = new HttpClient(
                handler ?? new FakeHttpMessageHandler(
                    _ => new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(
                            """{"candidates":[{"content":{"parts":[{"text":"Test reply"}]}}]}""",
                            Encoding.UTF8,
                            "application/json")
                    }));

            var factory = new FakeHttpClientFactory(client);

            return new ChatController(
                _context,
                configuration,
                factory);
        }


        [Fact]
        public async Task Ask_NullRequest_ShouldReturnValidationMessage()
        {
            // Arrange
            var controller = CreateController();

            // Act
            var result = await controller.Ask(null);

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
            var result = await controller.Ask(request);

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
            var result = await controller.Ask(request);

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
        public async Task Ask_MissingApiKey_ShouldReturnOfflineMessage()
        {
            // Arrange
            var controller = CreateController(apiKey: null);
            var request = new ChatAskRequest
            {
                Message = "What venues are available?"
            };

            // Act
            var result = await controller.Ask(request);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal(
                "The AI assistant is currently in offline mode because no Gemini API key is configured yet.",
                reply);
        }


        [Fact]
        public async Task Ask_ValidRequest_ShouldReturnGeminiResponse()
        {
            // Arrange
            const string expectedReply = "The available venues are listed in Venufied.";

            var handler = new FakeHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        $$"""
                        {
                            "candidates": [
                                {
                                    "content": {
                                        "parts": [
                                            { "text": "{{expectedReply}}" }
                                        ]
                                    }
                                }
                            ]
                        }
                        """,
                        Encoding.UTF8,
                        "application/json")
                });

            var controller = CreateController(handler: handler);

            var request = new ChatAskRequest
            {
                Message = "What venues are available?"
            };

            // Act
            var result = await controller.Ask(request);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal(expectedReply, reply);
        }


        [Fact]
        public async Task Ask_PrimaryModelRateLimited_ShouldTryFallbackModel()
        {
            // Arrange
            int requestCount = 0;
            var requestedModels = new List<string>();

            var handler = new FakeHttpMessageHandler(message =>
            {
                requestCount++;

                requestedModels.Add(
                    message.RequestUri!.AbsolutePath);

                if (requestCount == 1)
                {
                    return new HttpResponseMessage(
                        HttpStatusCode.TooManyRequests);
                }

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"candidates":[{"content":{"parts":[{"text":"Fallback response"}]}}]}""",
                        Encoding.UTF8,
                        "application/json")
                };
            });

            var controller = CreateController(handler: handler);

            var request = new ChatAskRequest
            {
                Message = "Tell me about PUP venues."
            };

            // Act
            var result = await controller.Ask(request);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal("Fallback response", reply);
            Assert.Equal(2, requestCount);

            Assert.Contains(
                "gemini-3.5-flash-lite:generateContent",
                requestedModels[0]);

            Assert.Contains(
                "gemini-2.5-flash-lite:generateContent",
                requestedModels[1]);
        }


        [Fact]
        public async Task Ask_ServerError_ShouldReturnHighTrafficMessage()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.InternalServerError));

            var controller = CreateController(handler: handler);

            var request = new ChatAskRequest
            {
                Message = "What is Venufied?"
            };

            // Act
            var result = await controller.Ask(request);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal(
                "Gemini is experiencing high traffic right now. Please wait a few seconds and ask again!",
                reply);
        }


        [Fact]
        public async Task Ask_EmptyGeminiResponse_ShouldReturnDefaultMessage()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"candidates":[]}""",
                        Encoding.UTF8,
                        "application/json")
                });

            var controller = CreateController(handler: handler);

            var request = new ChatAskRequest
            {
                Message = "Tell me about the booking system."
            };

            // Act
            var result = await controller.Ask(request);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal(
                "I couldn't generate a response for that. Please try rephrasing your question.",
                reply);
        }


        [Fact]
        public async Task Ask_ResponseContainsThoughtParts_ShouldIgnoreThoughts()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """
                        {
                            "candidates": [
                                {
                                    "content": {
                                        "parts": [
                                            {
                                                "thought": true,
                                                "text": "Internal reasoning"
                                            },
                                            {
                                                "text": "Public answer"
                                            }
                                        ]
                                    }
                                }
                            ]
                        }
                        """,
                        Encoding.UTF8,
                        "application/json")
                });

            var controller = CreateController(handler: handler);

            var request = new ChatAskRequest
            {
                Message = "What is Venufied?"
            };

            // Act
            var result = await controller.Ask(request);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal("Public answer", reply);
        }


        [Fact]
        public async Task Ask_InvalidGeminiJson_ShouldReturnUnavailableMessage()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        "Invalid JSON",
                        Encoding.UTF8,
                        "application/json")
                });

            var controller = CreateController(handler: handler);

            var request = new ChatAskRequest
            {
                Message = "What venues are available?"
            };

            // Act
            var result = await controller.Ask(request);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal(
                "The AI assistant is temporarily unavailable. You can still browse /Venues or /CalendarEvents directly!",
                reply);
        }


        [Fact]
        public async Task Ask_MultipleTextParts_ShouldCombineGeminiResponse()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler(_ =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """
                        {
                            "candidates": [
                                {
                                    "content": {
                                        "parts": [
                                            { "text": "Hello " },
                                            { "text": "from " },
                                            { "text": "Venufied!" }
                                        ]
                                    }
                                }
                            ]
                        }
                        """,
                        Encoding.UTF8,
                        "application/json")
                });

            var controller = CreateController(handler: handler);

            var request = new ChatAskRequest
            {
                Message = "Introduce Venufied."
            };

            // Act
            var result = await controller.Ask(request);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal("Hello from Venufied!", reply);
        }


        [Fact]
        public async Task Ask_HttpException_ShouldReturnUnavailableMessage()
        {
            // Arrange
            var handler = new FakeHttpMessageHandler(_ =>
                throw new HttpRequestException("Connection failed"));

            var controller = CreateController(handler: handler);

            var request = new ChatAskRequest
            {
                Message = "What is Venufied?"
            };

            // Act
            var result = await controller.Ask(request);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);
            var reply = jsonResult.Value!
                .GetType()
                .GetProperty("reply")!
                .GetValue(jsonResult.Value);

            Assert.Equal(
                "The AI assistant is temporarily unavailable. You can still browse /Venues or /CalendarEvents directly!",
                reply);
        }
    }

    public class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _response;

        public FakeHttpMessageHandler(
            Func<HttpRequestMessage, HttpResponseMessage> response)
        {
            _response = response;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_response(request));
        }
    }


    public class FakeHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpClient _client;

        public FakeHttpClientFactory(HttpClient client)
        {
            _client = client;
        }

        public HttpClient CreateClient(string name)
        {
            return _client;
        }
    }
}
