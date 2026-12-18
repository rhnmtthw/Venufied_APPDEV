
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using Xunit;
using Assert = Xunit.Assert;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Tests.Models
{
    public class BookingEquipmentTests
    {
        private IList<ValidationResult> ValidateModel(
            BookingEquipment equipment)
        {
            var validationResults = new List<ValidationResult>();

            var validationContext = new ValidationContext(equipment);

            Validator.TryValidateObject(
                equipment,
                validationContext,
                validationResults,
                validateAllProperties: true
            );

            return validationResults;
        }

        [Fact]
        public void BookingEquipment_DefaultValues_ShouldBeCorrect()
        {
            // Arrange
            var equipment = new BookingEquipment();

            // Act
            var id = equipment.Id;
            var bookingId = equipment.BookingId;
            var itemName = equipment.ItemName;
            var wattage = equipment.Wattage;
            var hoursUsed = equipment.HoursUsed;
            var booking = equipment.Booking;

            // Assert
            Assert.Equal(0, id);
            Assert.Equal(0, bookingId);
            Assert.Equal(string.Empty, itemName);
            Assert.Equal(0, wattage);
            Assert.Equal(0m, hoursUsed);
            Assert.Null(booking);
        }

        [Fact]
        public void BookingEquipment_Properties_ShouldBeAssignedCorrectly()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                Id = 1,
                BookingId = 10,
                ItemName = "Air Conditioner",
                Wattage = 1500,
                HoursUsed = 8.5m
            };

            // Act
            var id = equipment.Id;
            var bookingId = equipment.BookingId;
            var itemName = equipment.ItemName;
            var wattage = equipment.Wattage;
            var hoursUsed = equipment.HoursUsed;

            // Assert
            Assert.Equal(1, id);
            Assert.Equal(10, bookingId);
            Assert.Equal("Air Conditioner", itemName);
            Assert.Equal(1500, wattage);
            Assert.Equal(8.5m, hoursUsed);
        }

        [Fact]
        public void BookingEquipment_Booking_ShouldAcceptValidObject()
        {
            // Arrange
            var booking = new Booking();

            var equipment = new BookingEquipment
            {
                Booking = booking
            };

            // Act
            var result = equipment.Booking;

            // Assert
            Assert.NotNull(result);
            Assert.Same(booking, result);
        }

        [Fact]
        public void BookingEquipment_ItemNameIsEmpty_ShouldFailValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = "",
                Wattage = 1000,
                HoursUsed = 8m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(BookingEquipment.ItemName))
            );
        }

        [Fact]
        public void BookingEquipment_ItemNameExceeds120Characters_ShouldFailValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = new string('A', 121),
                Wattage = 1000,
                HoursUsed = 8m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(BookingEquipment.ItemName))
            );
        }

        [Fact]
        public void BookingEquipment_ItemNameAt120Characters_ShouldPassValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = new string('A', 120),
                Wattage = 1000,
                HoursUsed = 8m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Empty(results);
        }

        [Fact]
        public void BookingEquipment_WattageBelowMinimum_ShouldFailValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = "Electric Fan",
                Wattage = 0,
                HoursUsed = 8m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(BookingEquipment.Wattage))
            );
        }

        [Fact]
        public void BookingEquipment_WattageExceedsMaximum_ShouldFailValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = "Air Conditioner",
                Wattage = 100001,
                HoursUsed = 8m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(BookingEquipment.Wattage))
            );
        }

        [Fact]
        public void BookingEquipment_WattageAtMinimum_ShouldPassValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = "Electric Fan",
                Wattage = 1,
                HoursUsed = 8m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Empty(results);
        }

        [Fact]
        public void BookingEquipment_WattageAtMaximum_ShouldPassValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = "Industrial Equipment",
                Wattage = 100000,
                HoursUsed = 8m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Empty(results);
        }

        [Fact]
        public void BookingEquipment_HoursUsedBelowMinimum_ShouldFailValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = "Electric Fan",
                Wattage = 100,
                HoursUsed = 0.4m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(BookingEquipment.HoursUsed))
            );
        }

        [Fact]
        public void BookingEquipment_HoursUsedExceedsMaximum_ShouldFailValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = "Air Conditioner",
                Wattage = 1500,
                HoursUsed = 24.1m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(BookingEquipment.HoursUsed))
            );
        }

        [Fact]
        public void BookingEquipment_HoursUsedAtMinimum_ShouldPassValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = "Electric Fan",
                Wattage = 100,
                HoursUsed = 0.5m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Empty(results);
        }

        [Fact]
        public void BookingEquipment_HoursUsedAtMaximum_ShouldPassValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = "Air Conditioner",
                Wattage = 1500,
                HoursUsed = 24m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Empty(results);
        }

        [Fact]
        public void BookingEquipment_ValidData_ShouldPassValidation()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                Id = 1,
                BookingId = 10,
                ItemName = "Projector",
                Wattage = 350,
                HoursUsed = 5.5m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Empty(results);
        }

        [Fact]
        public void BookingEquipment_InvalidData_ShouldReturnValidationErrors()
        {
            // Arrange
            var equipment = new BookingEquipment
            {
                BookingId = 1,
                ItemName = new string('A', 121),
                Wattage = 0,
                HoursUsed = 25m
            };

            // Act
            var results = ValidateModel(equipment);

            // Assert
            Assert.Equal(3, results.Count);

            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(BookingEquipment.ItemName))
            );

            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(BookingEquipment.Wattage))
            );

            Assert.Contains(results, r =>
                r.MemberNames.Contains(nameof(BookingEquipment.HoursUsed))
            );
        }
    }
}
