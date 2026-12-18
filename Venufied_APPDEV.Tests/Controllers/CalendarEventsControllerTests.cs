
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Venufied_APPDEV.Controllers;
using Venufied_APPDEV.Data;
using Venufied_APPDEV.Models;
using Xunit;
using Assert = Xunit.Assert;

namespace Venufied_APPDEV.Tests.Controllers
{
    public class CalendarEventsControllerTests
    {
        private ApplicationDbContext GetDatabaseContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private static CalendarEvent CreateSampleEvent()
        {
            return new CalendarEvent
            {
                Id = 1,
                Title = "University Foundation Day",
                EventType = CalendarEventType.UniversityEvent,
                Description = "Annual university celebration.",
                StartDateTime = new DateTime(2026, 12, 20, 8, 0, 0),
                EndDateTime = new DateTime(2026, 12, 20, 17, 0, 0),
                BlocksVenues = true
            };
        }

        [Fact]
        public async Task Index_ShouldReturnViewWithCalendarEvents()
        {
            // Arrange
            using var context = GetDatabaseContext();

            context.CalendarEvents.Add(CreateSampleEvent());
            await context.SaveChangesAsync();

            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<List<CalendarEvent>>(
                viewResult.Model);

            Assert.Single(model);
            Assert.Equal("University Foundation Day", model[0].Title);
        }

        [Fact]
        public async Task Index_NoEvents_ShouldReturnEmptyList()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Index();

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsAssignableFrom<List<CalendarEvent>>(
                viewResult.Model);

            Assert.Empty(model);
        }

        [Fact]
        public async Task Details_ValidId_ShouldReturnEvent()
        {
            // Arrange
            using var context = GetDatabaseContext();

            context.CalendarEvents.Add(CreateSampleEvent());
            await context.SaveChangesAsync();

            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Details(1);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<CalendarEvent>(viewResult.Model);

            Assert.Equal(1, model.Id);
            Assert.Equal("University Foundation Day", model.Title);
        }

        [Fact]
        public async Task Details_NullId_ShouldReturnNotFound()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Details(null);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        
        [Fact]
        public async Task Details_InvalidId_ShouldReturnNotFound()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Details(999);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Create_Get_ShouldReturnView()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Create();

            // Assert
            Assert.IsType<ViewResult>(result);
            Assert.NotNull(controller.ViewBag.VenueId);
        }

        [Fact]
        public async Task Create_ValidEvent_ShouldSaveAndRedirect()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            var calendarEvent = CreateSampleEvent();

            // Act
            var result = await controller.Create(calendarEvent);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal(nameof(CalendarEventsController.Index),
                redirectResult.ActionName);

            Assert.Equal(1, await context.CalendarEvents.CountAsync());

            var savedEvent = await context.CalendarEvents.FirstAsync();

            Assert.Equal("University Foundation Day", savedEvent.Title);
        }

        [Fact]
        public async Task Create_EndDateBeforeStartDate_ShouldReturnView()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            var calendarEvent = CreateSampleEvent();
            calendarEvent.EndDateTime = calendarEvent.StartDateTime.AddHours(-1);

            // Act
            var result = await controller.Create(calendarEvent);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);

            Assert.Same(calendarEvent, viewResult.Model);
            Assert.False(controller.ModelState.IsValid);
            Assert.True(controller.ModelState.ContainsKey("EndDateTime"));

            Assert.Equal(0, await context.CalendarEvents.CountAsync());
            Assert.NotNull(controller.ViewBag.VenueId);
        }

        [Fact]
        public async Task Create_InvalidModel_ShouldReturnView()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            controller.ModelState.AddModelError(
                "Title", "Title is required.");

            var calendarEvent = CreateSampleEvent();

            // Act
            var result = await controller.Create(calendarEvent);

            // Assert
            Assert.IsType<ViewResult>(result);
            Assert.Equal(0, await context.CalendarEvents.CountAsync());
            Assert.NotNull(controller.ViewBag.VenueId);
        }

        [Fact]
        public async Task Edit_Get_ValidId_ShouldReturnEvent()
        {
            // Arrange
            using var context = GetDatabaseContext();

            context.CalendarEvents.Add(CreateSampleEvent());
            await context.SaveChangesAsync();

            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Edit(1);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<CalendarEvent>(viewResult.Model);

            Assert.Equal(1, model.Id);
            Assert.Equal("University Foundation Day", model.Title);
            Assert.NotNull(controller.ViewBag.VenueId);
        }

        [Fact]
        public async Task Edit_Get_NullId_ShouldReturnNotFound()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Edit(null);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Edit_Get_InvalidId_ShouldReturnNotFound()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Edit(999);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Edit_ValidEvent_ShouldUpdateAndRedirect()
        {
            // Arrange
            using var context = GetDatabaseContext();

            context.CalendarEvents.Add(CreateSampleEvent());
            await context.SaveChangesAsync();

            var controller = new CalendarEventsController(context);

            var updatedEvent = CreateSampleEvent();
            updatedEvent.Title = "Updated University Event";
            updatedEvent.Description = "Updated event description.";

            // Act
            var result = await controller.Edit(1, updatedEvent);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal(nameof(CalendarEventsController.Index),
                redirectResult.ActionName);

            var savedEvent = await context.CalendarEvents.FindAsync(1);

            Assert.NotNull(savedEvent);
            Assert.Equal("Updated University Event", savedEvent.Title);
            Assert.Equal("Updated event description.", savedEvent.Description);
        }

        [Fact]
        public async Task Edit_MismatchedId_ShouldReturnNotFound()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            var calendarEvent = CreateSampleEvent();

            // Act
            var result = await controller.Edit(2, calendarEvent);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Edit_InvalidDateRange_ShouldReturnView()
        {
            // Arrange
            using var context = GetDatabaseContext();

            context.CalendarEvents.Add(CreateSampleEvent());
            await context.SaveChangesAsync();

            var controller = new CalendarEventsController(context);

            var updatedEvent = CreateSampleEvent();
            updatedEvent.EndDateTime = updatedEvent.StartDateTime.AddHours(-1);

            // Act
            var result = await controller.Edit(1, updatedEvent);

            // Assert
            Assert.IsType<ViewResult>(result);
            Assert.False(controller.ModelState.IsValid);
            Assert.NotNull(controller.ViewBag.VenueId);

            var savedEvent = await context.CalendarEvents.FindAsync(1);

            Assert.NotNull(savedEvent);
            Assert.Equal("University Foundation Day", savedEvent.Title);
        }

        [Fact]
        public async Task Edit_NonexistentEvent_ShouldReturnNotFound()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            var calendarEvent = CreateSampleEvent();

            // Act
            var result = await controller.Edit(1, calendarEvent);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Delete_Get_ValidId_ShouldReturnEvent()
        {
            // Arrange
            using var context = GetDatabaseContext();

            context.CalendarEvents.Add(CreateSampleEvent());
            await context.SaveChangesAsync();

            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Delete(1);

            // Assert
            var viewResult = Assert.IsType<ViewResult>(result);
            var model = Assert.IsType<CalendarEvent>(viewResult.Model);

            Assert.Equal(1, model.Id);
            Assert.Equal("University Foundation Day", model.Title);
        }

        [Fact]
        public async Task Delete_Get_NullId_ShouldReturnNotFound()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Delete(null);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task Delete_Get_InvalidId_ShouldReturnNotFound()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.Delete(999);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task DeleteConfirmed_ValidId_ShouldDeleteAndRedirect()
        {
            // Arrange
            using var context = GetDatabaseContext();

            context.CalendarEvents.Add(CreateSampleEvent());
            await context.SaveChangesAsync();

            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.DeleteConfirmed(1);

            // Assert
            var redirectResult = Assert.IsType<RedirectToActionResult>(result);

            Assert.Equal(nameof(CalendarEventsController.Index),
                redirectResult.ActionName);

            Assert.Equal(0, await context.CalendarEvents.CountAsync());
        }

        [Fact]
        public async Task DeleteConfirmed_InvalidId_ShouldReturnNotFound()
        {
            // Arrange
            using var context = GetDatabaseContext();
            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.DeleteConfirmed(999);

            // Assert
            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetUnifiedCalendarEvents_ShouldReturnCalendarEvents()
        {
            // Arrange
            using var context = GetDatabaseContext();

            context.CalendarEvents.Add(CreateSampleEvent());
            await context.SaveChangesAsync();

            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.GetUnifiedCalendarEvents(
                null, null, null);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);

            var events = Assert.IsAssignableFrom<IEnumerable<object>>(
                jsonResult.Value);

            var eventList = events.ToList();

            Assert.Single(eventList);

            var eventData = eventList[0];

            Assert.Equal("event-1",
                eventData.GetType().GetProperty("id")?.GetValue(eventData));

            Assert.Equal("University Foundation Day",
                eventData.GetType().GetProperty("title")?.GetValue(eventData));
        }

        [Fact]
        public async Task GetUnifiedCalendarEvents_DateFilter_ShouldReturnMatchingEvents()
        {
            // Arrange
            using var context = GetDatabaseContext();

            var matchingEvent = CreateSampleEvent();

            var outsideEvent = CreateSampleEvent();
            outsideEvent.Id = 2;
            outsideEvent.Title = "Outside Date Range";
            outsideEvent.StartDateTime = new DateTime(2027, 1, 10, 8, 0, 0);
            outsideEvent.EndDateTime = new DateTime(2027, 1, 10, 17, 0, 0);

            context.CalendarEvents.AddRange(matchingEvent, outsideEvent);
            await context.SaveChangesAsync();

            var controller = new CalendarEventsController(context);

            var start = new DateTime(2026, 12, 19);
            var end = new DateTime(2026, 12, 21);

            // Act
            var result = await controller.GetUnifiedCalendarEvents(
                start, end, null);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);

            var events = Assert.IsAssignableFrom<IEnumerable<object>>(
                jsonResult.Value);

            Assert.Single(events);
        }

        [Fact]
        public async Task GetUnifiedCalendarEvents_VenueFilter_ShouldReturnMatchingEvents()
        {
            // Arrange
            using var context = GetDatabaseContext();

            var globalEvent = CreateSampleEvent();

            var selectedVenueEvent = CreateSampleEvent();
            selectedVenueEvent.Id = 2;
            selectedVenueEvent.Title = "Selected Venue Event";
            selectedVenueEvent.VenueId = 5;

            var otherVenueEvent = CreateSampleEvent();
            otherVenueEvent.Id = 3;
            otherVenueEvent.Title = "Other Venue Event";
            otherVenueEvent.VenueId = 10;

            context.CalendarEvents.AddRange(
                globalEvent, selectedVenueEvent, otherVenueEvent);

            await context.SaveChangesAsync();

            var controller = new CalendarEventsController(context);

            // Act
            var result = await controller.GetUnifiedCalendarEvents(
                null, null, 5);

            // Assert
            var jsonResult = Assert.IsType<JsonResult>(result);

            var events = Assert.IsAssignableFrom<IEnumerable<object>>(
                jsonResult.Value);

            var eventList = events.ToList();

            Assert.Equal(2, eventList.Count);
        }
    }
}
