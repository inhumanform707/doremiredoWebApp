using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace doremiredoWebApp.Migrations
{
    /// <inheritdoc />
    public partial class ScheduleStudentMgmt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttendanceStatus",
                table: "ScheduleStudents");

            migrationBuilder.AddColumn<TimeSpan>(
                name: "CheckInTime",
                table: "ScheduleStudents",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "CheckOutTime",
                table: "ScheduleStudents",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "ScheduleStudents",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CheckInTime",
                table: "ScheduleStudents");

            migrationBuilder.DropColumn(
                name: "CheckOutTime",
                table: "ScheduleStudents");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "ScheduleStudents");

            migrationBuilder.AddColumn<string>(
                name: "AttendanceStatus",
                table: "ScheduleStudents",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
