using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanArchitecture.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSmtpSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SmtpDisplayName",
                table: "settings",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "Ardh Property Management");

            migrationBuilder.AddColumn<string>(
                name: "SmtpFrom",
                table: "settings",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SmtpHost",
                table: "settings",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SmtpPasswordEncrypted",
                table: "settings",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "SmtpPort",
                table: "settings",
                type: "int",
                nullable: false,
                defaultValue: 465);

            migrationBuilder.AddColumn<bool>(
                name: "SmtpUseSsl",
                table: "settings",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "SmtpUsername",
                table: "settings",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SmtpDisplayName",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "SmtpFrom",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "SmtpHost",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "SmtpPasswordEncrypted",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "SmtpPort",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "SmtpUseSsl",
                table: "settings");

            migrationBuilder.DropColumn(
                name: "SmtpUsername",
                table: "settings");
        }
    }
}
