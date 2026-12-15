using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8117_CandidateEducationSkillLanguage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CandidateEducations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EducationLevelCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CourseCode = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    FieldOfStudy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Institution = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CompletionYear = table.Column<int>(type: "int", nullable: true),
                    IsHighest = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateEducations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateEducations_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateLanguages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LanguageCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SpeakingLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ReadingLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    WritingLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateLanguages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateLanguages_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateSkills",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SkillId = table.Column<long>(type: "bigint", nullable: false),
                    Proficiency = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ExperienceMonths = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    LastUsedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSkills", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateSkills_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CandidateSkills_Skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "Skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateEducations_Profile_Level",
                table: "CandidateEducations",
                columns: new[] { "CandidateProfileId", "EducationLevelCode" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateEducations_VerificationStatus",
                table: "CandidateEducations",
                column: "VerificationStatus");

            migrationBuilder.CreateIndex(
                name: "UX_CandidateEducations_Profile_Highest",
                table: "CandidateEducations",
                column: "CandidateProfileId",
                unique: true,
                filter: "[IsHighest] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateLanguages_LanguageCode",
                table: "CandidateLanguages",
                column: "LanguageCode");

            migrationBuilder.CreateIndex(
                name: "UX_CandidateLanguages_Profile_Language",
                table: "CandidateLanguages",
                columns: new[] { "CandidateProfileId", "LanguageCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSkills_Proficiency",
                table: "CandidateSkills",
                column: "Proficiency");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSkills_SkillId",
                table: "CandidateSkills",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "UX_CandidateSkills_Profile_Skill",
                table: "CandidateSkills",
                columns: new[] { "CandidateProfileId", "SkillId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateEducations");

            migrationBuilder.DropTable(
                name: "CandidateLanguages");

            migrationBuilder.DropTable(
                name: "CandidateSkills");
        }
    }
}
