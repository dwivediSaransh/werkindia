using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_210_CandidateSearchProjection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CandidateSearchProjections",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ProfileStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VisibilityStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DiscoverabilityStatus = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    IsSearchable = table.Column<bool>(type: "bit", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RoleName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    JobFamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    JobFamilyName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    SpecialisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SpecialisationName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ExperienceMonths = table.Column<int>(type: "int", nullable: false),
                    CurrentSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ExpectedSalary = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    NoticePeriodDays = table.Column<int>(type: "int", nullable: true),
                    PrimaryGeographyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    State = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    District = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Pincode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    PreferredWorkMode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    PreferredEngagementMode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    WillingToRelocate = table.Column<bool>(type: "bit", nullable: false),
                    HighestEducationLevel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EducationFieldOfStudy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IsIdentityVerified = table.Column<bool>(type: "bit", nullable: false),
                    IsMobileVerified = table.Column<bool>(type: "bit", nullable: false),
                    IsEmailVerified = table.Column<bool>(type: "bit", nullable: false),
                    IsCriminalCheckCleared = table.Column<bool>(type: "bit", nullable: false),
                    ProfileCompletenessPct = table.Column<int>(type: "int", nullable: false),
                    VerificationFlagsCsv = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastActiveAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSearchProjections", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchProjections_CandidateProfileId",
                schema: "dbo",
                table: "CandidateSearchProjections",
                column: "CandidateProfileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchProjections_Searchable_Location",
                schema: "dbo",
                table: "CandidateSearchProjections",
                columns: new[] { "IsSearchable", "City", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchProjections_Searchable_Role_Exp",
                schema: "dbo",
                table: "CandidateSearchProjections",
                columns: new[] { "IsSearchable", "RoleId", "ExperienceMonths" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateSearchProjections",
                schema: "dbo");
        }
    }
}
