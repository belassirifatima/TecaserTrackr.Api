using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TecaserTrackr.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemoveMoisColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Mois",
                table: "Pointages");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Mois",
                table: "Pointages",
                type: "TEXT",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }
    }
}
