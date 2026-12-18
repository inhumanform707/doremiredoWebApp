using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace doremiredoWebApp.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurringScheduleFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastGeneratedDate",
                table: "Schedules",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxOccurrences",
                table: "Schedules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "OccurrencesGenerated",
                table: "Schedules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "OriginalStartDate",
                table: "Schedules",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastGeneratedDate",
                table: "Schedules");

            migrationBuilder.DropColumn(
                name: "MaxOccurrences",
                table: "Schedules");

            migrationBuilder.DropColumn(
                name: "OccurrencesGenerated",
                table: "Schedules");

            migrationBuilder.DropColumn(
                name: "OriginalStartDate",
                table: "Schedules");
        }
    }
}
