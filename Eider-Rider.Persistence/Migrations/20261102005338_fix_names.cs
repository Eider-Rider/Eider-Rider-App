using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Eider_Rider.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class fix_names : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cars_AspNetUsers_UserId",
                table: "Cars");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "Cars",
                newName: "DriverId");

            migrationBuilder.RenameIndex(
                name: "IX_Cars_UserId",
                table: "Cars",
                newName: "IX_Cars_DriverId");

            migrationBuilder.AddForeignKey(
                name: "FK_Cars_AspNetUsers_DriverId",
                table: "Cars",
                column: "DriverId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cars_AspNetUsers_DriverId",
                table: "Cars");

            migrationBuilder.RenameColumn(
                name: "DriverId",
                table: "Cars",
                newName: "UserId");

            migrationBuilder.RenameIndex(
                name: "IX_Cars_DriverId",
                table: "Cars",
                newName: "IX_Cars_UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Cars_AspNetUsers_UserId",
                table: "Cars",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
