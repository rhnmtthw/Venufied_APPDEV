using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Venufied_APPDEV.Migrations;

/// <inheritdoc />
public partial class _20261217140017_AddFamoFormAndSignatoryFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ApproverName",
            table: "Bookings",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "CollegeDeanName",
            table: "Bookings",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "DepartmentChairpersonName",
            table: "Bookings",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "EventHeadOrganizerName",
            table: "Bookings",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "FacultyAdviserName",
            table: "Bookings",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ApproverName",
            table: "Bookings");

        migrationBuilder.DropColumn(
            name: "CollegeDeanName",
            table: "Bookings");

        migrationBuilder.DropColumn(
            name: "DepartmentChairpersonName",
            table: "Bookings");

        migrationBuilder.DropColumn(
            name: "EventHeadOrganizerName",
            table: "Bookings");

        migrationBuilder.DropColumn(
            name: "FacultyAdviserName",
            table: "Bookings");
    }
}
