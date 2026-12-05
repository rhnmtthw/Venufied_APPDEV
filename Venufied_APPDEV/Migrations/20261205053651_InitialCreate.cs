using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Venufied_APPDEV.Migrations;

/// <inheritdoc />
public partial class _20261205053651_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UserAccounts",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                IdNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                FullName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Birthdate = table.Column<DateOnly>(type: "date", nullable: false),
                Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Role = table.Column<int>(type: "int", nullable: false),
                OrgOrPosition = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                DepartmentOrOffice = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                AdminInviteTokenUsed = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                IsEmailVerified = table.Column<bool>(type: "bit", nullable: false),
                EmailOtpCode = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: true),
                OtpExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserAccounts", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Venues",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Location = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Capacity = table.Column<int>(type: "int", nullable: false),
                Amenity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                Guidelines = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                DayInitialFourHoursFee = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                DayExtensionHourlyRate = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                NightInitialFourHoursFee = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                NightExtensionHourlyRate = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                IsRentable = table.Column<bool>(type: "bit", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Venues", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Bookings",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserAccountId = table.Column<int>(type: "int", nullable: false),
                VenueId = table.Column<int>(type: "int", nullable: false),
                RequestingPartyOrOrg = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                PersonInCharge = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Position = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ContactNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                NatureOfActivity = table.Column<int>(type: "int", nullable: false),
                EventTitle = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Purpose = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                StartDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                EndDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                ExpectedAttendees = table.Column<int>(type: "int", nullable: false),
                EndorserOrAdviserName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                EndorsementPdfPath = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                EstimatedVenueRentalFee = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                AssessedEnergyFee = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                FinalTotalFee = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                IsVenueRentalWaived = table.Column<bool>(type: "bit", nullable: false),
                IsEnergyFeeWaived = table.Column<bool>(type: "bit", nullable: false),
                HasScheduleConflictWarning = table.Column<bool>(type: "bit", nullable: false),
                HasCapacityWarning = table.Column<bool>(type: "bit", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                FamoRemarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Bookings", x => x.Id);
                table.ForeignKey(
                    name: "FK_Bookings_UserAccounts_UserAccountId",
                    column: x => x.UserAccountId,
                    principalTable: "UserAccounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Bookings_Venues_VenueId",
                    column: x => x.VenueId,
                    principalTable: "Venues",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "CalendarEvents",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                EventType = table.Column<int>(type: "int", nullable: false),
                Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                StartDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                EndDateTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                BlocksVenues = table.Column<bool>(type: "bit", nullable: false),
                VenueId = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CalendarEvents", x => x.Id);
                table.ForeignKey(
                    name: "FK_CalendarEvents_Venues_VenueId",
                    column: x => x.VenueId,
                    principalTable: "Venues",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_UserAccountId",
            table: "Bookings",
            column: "UserAccountId");

        migrationBuilder.CreateIndex(
            name: "IX_Bookings_VenueId",
            table: "Bookings",
            column: "VenueId");

        migrationBuilder.CreateIndex(
            name: "IX_CalendarEvents_VenueId",
            table: "CalendarEvents",
            column: "VenueId");

        migrationBuilder.CreateIndex(
            name: "IX_UserAccounts_Email",
            table: "UserAccounts",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserAccounts_IdNumber",
            table: "UserAccounts",
            column: "IdNumber",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Bookings");

        migrationBuilder.DropTable(
            name: "CalendarEvents");

        migrationBuilder.DropTable(
            name: "UserAccounts");

        migrationBuilder.DropTable(
            name: "Venues");
    }
}
