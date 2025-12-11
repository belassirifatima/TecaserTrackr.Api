using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TecaserTrackr.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TauxHoraire",
                table: "Projets",
                newName: "TauxHoraireProjet");

            migrationBuilder.RenameColumn(
                name: "Montant",
                table: "Pointages",
                newName: "MontantPersonne");

            migrationBuilder.RenameColumn(
                name: "TauxHoraire",
                table: "AspNetUsers",
                newName: "TauxHorairePersonne");

            migrationBuilder.AddColumn<bool>(
                name: "MustChangePassword",
                table: "AspNetUsers",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MustChangePassword",
                table: "AspNetUsers");

            migrationBuilder.RenameColumn(
                name: "TauxHoraireProjet",
                table: "Projets",
                newName: "TauxHoraire");

            migrationBuilder.RenameColumn(
                name: "MontantPersonne",
                table: "Pointages",
                newName: "Montant");

            migrationBuilder.RenameColumn(
                name: "TauxHorairePersonne",
                table: "AspNetUsers",
                newName: "TauxHoraire");
        }
    }
}
