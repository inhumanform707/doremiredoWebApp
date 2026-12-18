using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace doremiredoWebApp.Migrations
{
    /// <inheritdoc />
    public partial class RenameDueDateToNextDueDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DueDate",
                table: "Payments",
                newName: "NextDueDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "NextDueDate",
                table: "Payments",
                newName: "DueDate");
        }
    }
}
