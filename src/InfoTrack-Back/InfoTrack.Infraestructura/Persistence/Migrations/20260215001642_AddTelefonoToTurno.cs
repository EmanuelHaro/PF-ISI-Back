using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InfoTrack.Infraestructura.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTelefonoToTurno : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Telefono",
                table: "Turno",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Telefono",
                table: "Turno");
        }
    }
}
