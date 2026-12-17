using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Venufied_APPDEV.Migrations;

/// <inheritdoc />
public partial class _20261217142851_AddOvpsasWorkflowAndEquipment : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ApprovedEventRequestPdfPath",
            table: "Bookings",
            type: "nvarchar(300)",
            maxLength: 300,
            nullable: true);

        migrationBuilder.AddColumn<decimal>(
            name: "AssessedVenueRentalFee",
            table: "Bookings",
            type: "decimal(10,2)",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "SecondaryEndorserName",
            table: "Bookings",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "BookingEquipments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                BookingId = table.Column<int>(type: "int", nullable: false),
                ItemName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Wattage = table.Column<int>(type: "int", nullable: false),
                HoursUsed = table.Column<decimal>(type: "decimal(5,2)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BookingEquipments", x => x.Id);
                table.ForeignKey(
                    name: "FK_BookingEquipments_Bookings_BookingId",
                    column: x => x.BookingId,
                    principalTable: "Bookings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_BookingEquipments_BookingId",
            table: "BookingEquipments",
            column: "BookingId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "BookingEquipments");

        migrationBuilder.DropColumn(
            name: "ApprovedEventRequestPdfPath",
            table: "Bookings");

        migrationBuilder.DropColumn(
            name: "AssessedVenueRentalFee",
            table: "Bookings");

        migrationBuilder.DropColumn(
            name: "SecondaryEndorserName",
            table: "Bookings");
    }
}
