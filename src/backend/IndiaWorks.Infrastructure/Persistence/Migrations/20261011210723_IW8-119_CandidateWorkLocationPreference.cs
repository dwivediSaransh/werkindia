using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8119_CandidateWorkLocationPreference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CandidateLocationPreferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GeographyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RadiusKm = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    IsCurrentLocation = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    WillingToRelocateHere = table.Column<bool>(type: "bit", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateLocationPreferences", x => x.Id);
                    table.CheckConstraint("CK_CandidateLocationPreferences_Priority", "[Priority] >= 1");
                    table.CheckConstraint("CK_CandidateLocationPreferences_RadiusKm", "[RadiusKm] IS NULL OR ([RadiusKm] >= 0 AND [RadiusKm] <= 500)");
                    table.ForeignKey(
                        name: "FK_CandidateLocationPreferences_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CandidateLocationPreferences_Geographies_GeographyId",
                        column: x => x.GeographyId,
                        principalTable: "Geographies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CandidateWorkPreferences",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PreferredEngagementModesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PreferredWorkModesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PreferredShiftTypesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ExpectedMonthlyMin = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ExpectedMonthlyMax = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    NoticePeriodDays = table.Column<int>(type: "int", nullable: true),
                    AvailableFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    WillingToRelocate = table.Column<bool>(type: "bit", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateWorkPreferences", x => x.Id);
                    table.CheckConstraint("CK_CandidateWorkPreferences_ExpectedMonthlyMax", "[ExpectedMonthlyMax] IS NULL OR [ExpectedMonthlyMax] >= 0");
                    table.CheckConstraint("CK_CandidateWorkPreferences_ExpectedMonthlyMin", "[ExpectedMonthlyMin] IS NULL OR [ExpectedMonthlyMin] >= 0");
                    table.CheckConstraint("CK_CandidateWorkPreferences_ExpectedMonthlyRange", "[ExpectedMonthlyMin] IS NULL OR [ExpectedMonthlyMax] IS NULL OR [ExpectedMonthlyMin] <= [ExpectedMonthlyMax]");
                    table.CheckConstraint("CK_CandidateWorkPreferences_NoticePeriodDays", "[NoticePeriodDays] IS NULL OR ([NoticePeriodDays] >= 0 AND [NoticePeriodDays] <= 365)");
                    table.ForeignKey(
                        name: "FK_CandidateWorkPreferences_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateLocationPreferences_Geography_Profile",
                table: "CandidateLocationPreferences",
                columns: new[] { "GeographyId", "CandidateProfileId" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateLocationPreferences_Profile_Priority",
                table: "CandidateLocationPreferences",
                columns: new[] { "CandidateProfileId", "Priority" });

            migrationBuilder.CreateIndex(
                name: "UX_CandidateLocationPreferences_Profile_Current",
                table: "CandidateLocationPreferences",
                column: "CandidateProfileId",
                unique: true,
                filter: "[IsCurrentLocation] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_CandidateLocationPreferences_Profile_Geography",
                table: "CandidateLocationPreferences",
                columns: new[] { "CandidateProfileId", "GeographyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateWorkPreferences_NoticePeriodDays",
                table: "CandidateWorkPreferences",
                column: "NoticePeriodDays");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateWorkPreferences_Relocation_AvailableFrom",
                table: "CandidateWorkPreferences",
                columns: new[] { "WillingToRelocate", "AvailableFrom" });

            migrationBuilder.CreateIndex(
                name: "UX_CandidateWorkPreferences_CandidateProfileId",
                table: "CandidateWorkPreferences",
                column: "CandidateProfileId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateLocationPreferences");

            migrationBuilder.DropTable(
                name: "CandidateWorkPreferences");
        }
    }
}
