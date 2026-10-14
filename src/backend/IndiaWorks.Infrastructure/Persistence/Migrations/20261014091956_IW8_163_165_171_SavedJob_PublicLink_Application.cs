using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_163_165_171_SavedJob_PublicLink_Application : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "CandidateApplication",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Source = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    AppliedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    LastStatusAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    WithdrawnAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CandidateProfileVersion = table.Column<long>(type: "bigint", nullable: true),
                    JobPostingVersion = table.Column<byte[]>(type: "varbinary(8)", maxLength: 8, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateApplication", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateApplication_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateApplication_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "JobPublicLink",
                schema: "dbo",
                columns: table => new
                {
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PublicCode = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(220)", maxLength: 220, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobPublicLink", x => x.JobPostingId);
                    table.ForeignKey(
                        name: "FK_JobPublicLink_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobShareLink",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Channel = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    AttributionTokenHash = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    IsRevoked = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobShareLink", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobShareLink_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_JobShareLink_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SavedJob",
                schema: "dbo",
                columns: table => new
                {
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SavedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedJob", x => new { x.CandidateProfileId, x.JobPostingId });
                    table.ForeignKey(
                        name: "FK_SavedJob_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SavedJob_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateApplication_Candidate_Time",
                schema: "dbo",
                table: "CandidateApplication",
                columns: new[] { "CandidateProfileId", "AppliedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateApplication_Job_Status_Time",
                schema: "dbo",
                table: "CandidateApplication",
                columns: new[] { "JobPostingId", "Status", "AppliedAt" });

            migrationBuilder.CreateIndex(
                name: "UQ_CandidateApplication",
                schema: "dbo",
                table: "CandidateApplication",
                columns: new[] { "CandidateProfileId", "JobPostingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UQ_JobPublicLink_Code",
                schema: "dbo",
                table: "JobPublicLink",
                column: "PublicCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobShareLink_CandidateProfileId",
                schema: "dbo",
                table: "JobShareLink",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_JobShareLink_Job",
                schema: "dbo",
                table: "JobShareLink",
                columns: new[] { "JobPostingId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SavedJob_Candidate_Time",
                schema: "dbo",
                table: "SavedJob",
                columns: new[] { "CandidateProfileId", "SavedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SavedJob_JobPostingId",
                schema: "dbo",
                table: "SavedJob",
                column: "JobPostingId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateApplication",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "JobPublicLink",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "JobShareLink",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "SavedJob",
                schema: "dbo");
        }
    }
}
