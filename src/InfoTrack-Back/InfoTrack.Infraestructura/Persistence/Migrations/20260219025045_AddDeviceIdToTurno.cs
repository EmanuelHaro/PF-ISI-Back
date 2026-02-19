using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InfoTrack.Infraestructura.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceIdToTurno : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DeviceId",
                table: "Turno",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeviceId",
                table: "Turno");
        }
    }
}
