using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CleanArchitecture.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReminderSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeSpan>(
                name: "ReminderSendTime",
                table: "settings",
                type: "time(0)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "reminder_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    audience = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    reminder_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    enabled = table.Column<bool>(type: "bit", nullable: false),
                    start_days_before = table.Column<int>(type: "int", nullable: true),
                    repeat_every_days = table.Column<int>(type: "int", nullable: false),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reminder_settings", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_reminder_settings_audience_reminder_type",
                table: "reminder_settings",
                columns: new[] { "audience", "reminder_type" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reminder_settings");

            migrationBuilder.DropColumn(
                name: "ReminderSendTime",
                table: "settings");
        }
    }
}
