using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8133_JobSearchProjection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JobSearchProjections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganisationName = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    IsOrganisationVerified = table.Column<bool>(type: "bit", nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DirectEmployer = table.Column<bool>(type: "bit", nullable: false),
                    OrganisationIndustryCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    EmployerSector = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EmployeeBand = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Title = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    DescriptionSnippet = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RoleName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    JobFamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    JobFamilyName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SpecialisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SpecialisationName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    WorkContext = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    WorkMode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EngagementMode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ShiftType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MinExperienceMonths = table.Column<int>(type: "int", nullable: true),
                    MaxExperienceMonths = table.Column<int>(type: "int", nullable: true),
                    FresherFriendly = table.Column<bool>(type: "bit", nullable: false),
                    MinEducationLevelCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    MinSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    MaxSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    PayFrequency = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    HasBonus = table.Column<bool>(type: "bit", nullable: false),
                    HasIncentive = table.Column<bool>(type: "bit", nullable: false),
                    PrimaryGeographyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PrimaryCity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PrimaryState = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Urgency = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VacancyCount = table.Column<int>(type: "int", nullable: true),
                    HasImmediateCall = table.Column<bool>(type: "bit", nullable: false),
                    HasWhatsAppContact = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PostedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    LastRefreshedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSearchProjections", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_JobPostingId",
                table: "JobSearchProjections",
                column: "JobPostingId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_OrganisationId",
                table: "JobSearchProjections",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_PrimaryGeographyId",
                table: "JobSearchProjections",
                column: "PrimaryGeographyId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_RoleId",
                table: "JobSearchProjections",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_SpecialisationId",
                table: "JobSearchProjections",
                column: "SpecialisationId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_Status_PostedAt",
                table: "JobSearchProjections",
                columns: new[] { "Status", "PostedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_Status_PrimaryGeographyId",
                table: "JobSearchProjections",
                columns: new[] { "Status", "PrimaryGeographyId" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_Status_RoleId",
                table: "JobSearchProjections",
                columns: new[] { "Status", "RoleId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobSearchProjections");
        }
    }
}
