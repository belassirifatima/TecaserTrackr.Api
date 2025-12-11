using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TecaserTrackr.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Affectations_AspNetUsers_PersonneId",
                table: "Affectations");

            migrationBuilder.DropForeignKey(
                name: "FK_Affectations_Projets_ProjetId",
                table: "Affectations");

            migrationBuilder.DropForeignKey(
                name: "FK_Pointages_AspNetUsers_PersonneId",
                table: "Pointages");

            migrationBuilder.DropForeignKey(
                name: "FK_Pointages_Projets_ProjetId",
                table: "Pointages");

            migrationBuilder.DropForeignKey(
                name: "FK_Pointages_Taches_TacheId",
                table: "Pointages");

            migrationBuilder.DropIndex(
                name: "IX_Pointages_PersonneId",
                table: "Pointages");

            migrationBuilder.DropIndex(
                name: "IX_Affectations_PersonneId",
                table: "Affectations");

            migrationBuilder.RenameIndex(
                name: "IX_Taches_ProjetId",
                table: "Taches",
                newName: "IX_Tache_ProjetId");

            migrationBuilder.RenameIndex(
                name: "IX_RefreshTokens_UserId",
                table: "RefreshTokens",
                newName: "IX_RefreshToken_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_Projets_CodeProjet",
                table: "Projets",
                newName: "IX_Projet_CodeProjet");

            migrationBuilder.RenameIndex(
                name: "IX_Pointages_TacheId",
                table: "Pointages",
                newName: "IX_Pointage_TacheId");

            migrationBuilder.RenameIndex(
                name: "IX_Pointages_ProjetId",
                table: "Pointages",
                newName: "IX_Pointage_ProjetId");

            migrationBuilder.RenameIndex(
                name: "IX_AspNetUsers_Email",
                table: "AspNetUsers",
                newName: "IX_Personne_Email");

            migrationBuilder.AlterColumn<bool>(
                name: "IsRevoked",
                table: "RefreshTokens",
                type: "INTEGER",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                table: "AspNetUsers",
                type: "INTEGER",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "INTEGER");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_Token",
                table: "RefreshTokens",
                column: "Token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pointage_Date",
                table: "Pointages",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_Pointage_PersonneId_Date",
                table: "Pointages",
                columns: new[] { "PersonneId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLog_Timestamp",
                table: "AuditLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLog_UserId",
                table: "AuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Affectation_PersonneId_ProjetId",
                table: "Affectations",
                columns: new[] { "PersonneId", "ProjetId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Affectations_AspNetUsers_PersonneId",
                table: "Affectations",
                column: "PersonneId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Affectations_Projets_ProjetId",
                table: "Affectations",
                column: "ProjetId",
                principalTable: "Projets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Pointages_AspNetUsers_PersonneId",
                table: "Pointages",
                column: "PersonneId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Pointages_Projets_ProjetId",
                table: "Pointages",
                column: "ProjetId",
                principalTable: "Projets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Pointages_Taches_TacheId",
                table: "Pointages",
                column: "TacheId",
                principalTable: "Taches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Affectations_AspNetUsers_PersonneId",
                table: "Affectations");

            migrationBuilder.DropForeignKey(
                name: "FK_Affectations_Projets_ProjetId",
                table: "Affectations");

            migrationBuilder.DropForeignKey(
                name: "FK_Pointages_AspNetUsers_PersonneId",
                table: "Pointages");

            migrationBuilder.DropForeignKey(
                name: "FK_Pointages_Projets_ProjetId",
                table: "Pointages");

            migrationBuilder.DropForeignKey(
                name: "FK_Pointages_Taches_TacheId",
                table: "Pointages");

            migrationBuilder.DropIndex(
                name: "IX_RefreshToken_Token",
                table: "RefreshTokens");

            migrationBuilder.DropIndex(
                name: "IX_Pointage_Date",
                table: "Pointages");

            migrationBuilder.DropIndex(
                name: "IX_Pointage_PersonneId_Date",
                table: "Pointages");

            migrationBuilder.DropIndex(
                name: "IX_AuditLog_Timestamp",
                table: "AuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_AuditLog_UserId",
                table: "AuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_Affectation_PersonneId_ProjetId",
                table: "Affectations");

            migrationBuilder.RenameIndex(
                name: "IX_Tache_ProjetId",
                table: "Taches",
                newName: "IX_Taches_ProjetId");

            migrationBuilder.RenameIndex(
                name: "IX_RefreshToken_UserId",
                table: "RefreshTokens",
                newName: "IX_RefreshTokens_UserId");

            migrationBuilder.RenameIndex(
                name: "IX_Projet_CodeProjet",
                table: "Projets",
                newName: "IX_Projets_CodeProjet");

            migrationBuilder.RenameIndex(
                name: "IX_Pointage_TacheId",
                table: "Pointages",
                newName: "IX_Pointages_TacheId");

            migrationBuilder.RenameIndex(
                name: "IX_Pointage_ProjetId",
                table: "Pointages",
                newName: "IX_Pointages_ProjetId");

            migrationBuilder.RenameIndex(
                name: "IX_Personne_Email",
                table: "AspNetUsers",
                newName: "IX_AspNetUsers_Email");

            migrationBuilder.AlterColumn<bool>(
                name: "IsRevoked",
                table: "RefreshTokens",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldDefaultValue: false);

            migrationBuilder.AlterColumn<bool>(
                name: "IsActive",
                table: "AspNetUsers",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "INTEGER",
                oldDefaultValue: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pointages_PersonneId",
                table: "Pointages",
                column: "PersonneId");

            migrationBuilder.CreateIndex(
                name: "IX_Affectations_PersonneId",
                table: "Affectations",
                column: "PersonneId");

            migrationBuilder.AddForeignKey(
                name: "FK_Affectations_AspNetUsers_PersonneId",
                table: "Affectations",
                column: "PersonneId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Affectations_Projets_ProjetId",
                table: "Affectations",
                column: "ProjetId",
                principalTable: "Projets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Pointages_AspNetUsers_PersonneId",
                table: "Pointages",
                column: "PersonneId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Pointages_Projets_ProjetId",
                table: "Pointages",
                column: "ProjetId",
                principalTable: "Projets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Pointages_Taches_TacheId",
                table: "Pointages",
                column: "TacheId",
                principalTable: "Taches",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
