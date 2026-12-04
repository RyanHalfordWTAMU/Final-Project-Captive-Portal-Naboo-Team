using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinalProjectCaptivePortalNabooTeam.Migrations
{
    /// <inheritdoc />
    public partial class AddAdvertisementUploads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentType",
                table: "Advertisements",
                type: "TEXT",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Height",
                table: "Advertisements",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LinkUrl",
                table: "Advertisements",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StoredFileName",
                table: "Advertisements",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Width",
                table: "Advertisements",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Advertisements_StoredFileName",
                table: "Advertisements",
                column: "StoredFileName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Advertisements_StoredFileName",
                table: "Advertisements");

            migrationBuilder.DropColumn(
                name: "ContentType",
                table: "Advertisements");

            migrationBuilder.DropColumn(
                name: "Height",
                table: "Advertisements");

            migrationBuilder.DropColumn(
                name: "LinkUrl",
                table: "Advertisements");

            migrationBuilder.DropColumn(
                name: "StoredFileName",
                table: "Advertisements");

            migrationBuilder.DropColumn(
                name: "Width",
                table: "Advertisements");
        }
    }
}
