using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WarrancyBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddSupportTicketScreenshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ScreenshotUrl",
                table: "SupportTickets",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScreenshotUrl",
                table: "SupportTickets");
        }
    }
}
