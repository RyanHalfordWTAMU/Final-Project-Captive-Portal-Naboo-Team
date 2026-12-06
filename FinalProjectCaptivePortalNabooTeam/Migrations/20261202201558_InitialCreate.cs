using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinalProjectCaptivePortalNabooTeam.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Advertisements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ImageReference = table.Column<string>(type: "TEXT", maxLength: 2048, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    AlternateText = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Advertisements", x => x.Id);
                });

            // Seed only when the database is created so deleted ads stay deleted.
            migrationBuilder.Sql("""
                INSERT INTO Advertisements
                    (Name, ImageReference, Description, AlternateText, IsActive, CreatedAtUtc)
                VALUES
                    ('WTAMU Campus', '/images/WTAMU-Campus.png',
                     'Discover life and learning at West Texas A&M University.',
                     'Students walking together on a sunny college campus', 1, CURRENT_TIMESTAMP);
                """);

            migrationBuilder.CreateTable(
                name: "GuestSubmissions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Email = table.Column<string>(type: "TEXT", maxLength: 320, nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TermsAccepted = table.Column<bool>(type: "INTEGER", nullable: false),
                    TermsAcceptedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    RecruitmentMarketingConsent = table.Column<bool>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GuestSubmissions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Advertisements_IsActive",
                table: "Advertisements",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_GuestSubmissions_SubmittedAtUtc",
                table: "GuestSubmissions",
                column: "SubmittedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Advertisements");

            migrationBuilder.DropTable(
                name: "GuestSubmissions");
        }
    }
}
