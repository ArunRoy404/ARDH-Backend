using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanArchitecture.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBulkAttachmentLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BulkZipMaxFileSizeMb",
                table: "settings",
                type: "int",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.AddColumn<int>(
                name: "BulkZipMaxFiles",
                table: "settings",
                type: "int",
                nullable: false,
                defaultValue: 1000);

            migrationBuilder.AddColumn<int>(
                name: "BulkZipMaxSizeMb",
                table: "settings",
                type: "int",
                nullable: false,
                defaultValue: 100);

            migrationBuilder.AddColumn<string>(
                name: "attachments_zip_url",
                table: "bulk_uploads",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BulkZipMaxFileSizeMb",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "BulkZipMaxFiles",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "BulkZipMaxSizeMb",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "attachments_zip_url",
                table: "bulk_uploads");
        }
    }
}
