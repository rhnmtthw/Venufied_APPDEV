using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Venufied_APPDEV.Migrations;

/// <inheritdoc />
public partial class _20261217153818_AddOfficialReceiptFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "OfficialReceiptDate",
            table: "Bookings",
            type: "datetime2",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "OfficialReceiptNumber",
            table: "Bookings",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "OfficialReceiptDate",
            table: "Bookings");

        migrationBuilder.DropColumn(
            name: "OfficialReceiptNumber",
            table: "Bookings");
    }
}
