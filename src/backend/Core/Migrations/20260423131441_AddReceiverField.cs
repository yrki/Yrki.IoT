using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Core.Migrations
{
    /// <inheritdoc />
    public partial class AddReceiverField : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "receiver",
                table: "sensor_readings",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "receiver",
                table: "raw_payloads",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "receiver",
                table: "gateway_readings",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "receiver",
                table: "sensor_readings");

            migrationBuilder.DropColumn(
                name: "receiver",
                table: "raw_payloads");

            migrationBuilder.DropColumn(
                name: "receiver",
                table: "gateway_readings");
        }
    }
}
