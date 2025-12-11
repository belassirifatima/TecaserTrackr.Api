using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TecaserTrackr.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLastPasswordResetRequestToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastPasswordResetRequest",
                table: "AspNetUsers",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastPasswordResetRequest",
                table: "AspNetUsers");
        }
    }
}
