using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InfoTrack.Infraestructura.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPublicTokenToTurno : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PublicToken",
                table: "Turno",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PublicToken",
                table: "Turno");
        }
    }
}
