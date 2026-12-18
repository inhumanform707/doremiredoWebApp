using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace doremiredoWebApp.Migrations
{
    /// <inheritdoc />
    public partial class RevertingSnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Students_Email",
                table: "Students");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Students_Email",
                table: "Students",
                column: "Email");
        }
    }
}
