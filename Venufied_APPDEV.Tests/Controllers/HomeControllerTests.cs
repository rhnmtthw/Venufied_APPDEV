
using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Venufied_APPDEV.Controllers;
using Venufied_APPDEV.Models;
using Xunit;
using Assert = Xunit.Assert;

namespace Venufied_APPDEV.Tests.Controllers
{
    public class HomeControllerTests
    {
        private HomeController CreateController()
        {
            var controller = new HomeController();

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            };

            return controller;
        }

     

        [Fact]
        public void Index_ShouldReturnIndexView()
        {
            // Arrange
            var controller = CreateController();

            // Act
            var result = controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);

            Assert.Null(viewResult.ViewName);
            Assert.Null(viewResult.Model);
        }

      

        [Fact]
        public void Privacy_ShouldReturnPrivacyView()
        {
            // Arrange
            var controller = CreateController();

            // Act
            var result = controller.Privacy();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);

            Assert.Null(viewResult.ViewName);
            Assert.Null(viewResult.Model);
        }

    

        [Fact]
        public void Error_ShouldReturnErrorView()
        {
            // Arrange
            var controller = CreateController();

            // Act
            var result = controller.Error();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);

            Assert.Null(viewResult.ViewName);
            Assert.IsType<ErrorViewModel>(viewResult.Model);
        }


        [Fact]
        public void Error_ShouldContainHttpTraceIdentifier()
        {
            // Arrange
            var controller = CreateController();

            const string expectedRequestId = "test-request-123";

            controller.HttpContext.TraceIdentifier = expectedRequestId;

            // Act
            var result = controller.Error();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);

            var model = Assert.IsType<ErrorViewModel>(
                viewResult.Model);

            Assert.Equal(expectedRequestId, model.RequestId);
        }


        [Fact]
        public void Error_ShouldUseActivityIdWhenAvailable()
        {
            // Arrange
            var controller = CreateController();

            using var activity = new Activity("TestActivity");

            activity.Start();

            // Act
            var result = controller.Error();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);

            var model = Assert.IsType<ErrorViewModel>(
                viewResult.Model);

            Assert.Equal(activity.Id, model.RequestId);
        }


        [Fact]
        public void Error_ShouldReturnNonEmptyRequestId()
        {
            // Arrange
            var controller = CreateController();

            controller.HttpContext.TraceIdentifier = "fallback-request-id";

            // Act
            var result = controller.Error();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);

            var model = Assert.IsType<ErrorViewModel>(
                viewResult.Model);

            Assert.False(string.IsNullOrWhiteSpace(model.RequestId));
        }
    }
}
