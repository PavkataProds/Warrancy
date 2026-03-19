using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WarrancyBackend.Migrations
{
    /// <inheritdoc />
    public partial class AddNewDocumentFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NetAmount",
                table: "Documents");

            migrationBuilder.AlterColumn<string>(
                name: "Category",
                table: "Documents",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Contract_Notes",
                table: "Documents",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Invoice_Notes",
                table: "Documents",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "Documents",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Receipt_Currency",
                table: "Documents",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Receipt_Notes",
                table: "Documents",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Receipt_PaymentMethod",
                table: "Documents",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SimpleFileDocument_Category",
                table: "Documents",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StoreName",
                table: "Documents",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Warranty_Notes",
                table: "Documents",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentCategory",
                table: "DocumentElements",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                defaultValue: "document");

            migrationBuilder.AddColumn<string>(
                name: "ImageElement_AttachmentCategory",
                table: "DocumentElements",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                defaultValue: "document");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Contract_Notes",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "Invoice_Notes",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "Receipt_Currency",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "Receipt_Notes",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "Receipt_PaymentMethod",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "SimpleFileDocument_Category",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "StoreName",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "Warranty_Notes",
                table: "Documents");

            migrationBuilder.DropColumn(
                name: "AttachmentCategory",
                table: "DocumentElements");

            migrationBuilder.DropColumn(
                name: "ImageElement_AttachmentCategory",
                table: "DocumentElements");

            migrationBuilder.AlterColumn<string>(
                name: "Category",
                table: "Documents",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "NetAmount",
                table: "Documents",
                type: "decimal(18,2)",
                nullable: true);
        }
    }
}
