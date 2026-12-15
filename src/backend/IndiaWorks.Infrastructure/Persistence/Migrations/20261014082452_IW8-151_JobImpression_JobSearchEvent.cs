using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8151_JobImpression_JobSearchEvent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JobImpressions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SearchRequestId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Position = table.Column<int>(type: "int", nullable: true),
                    PromotionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ImpressedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobImpressions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobImpressions_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobImpressions_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobSearchEvents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FilterSchemaVersion = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)2),
                    FilterHash = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: false),
                    QueryTextHash = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: true),
                    GeographyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ResultCount = table.Column<int>(type: "int", nullable: true),
                    SortCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SearchIndexVersion = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    SearchedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSearchEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobSearchEvents_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobSearchEvents_Geographies_GeographyId",
                        column: x => x.GeographyId,
                        principalTable: "Geographies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JobImpressions_Candidate_Time",
                table: "JobImpressions",
                columns: new[] { "CandidateProfileId", "ImpressedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_JobImpressions_Job_Time",
                table: "JobImpressions",
                columns: new[] { "JobPostingId", "ImpressedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchEvents_Candidate_Time",
                table: "JobSearchEvents",
                columns: new[] { "CandidateProfileId", "SearchedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchEvents_GeographyId",
                table: "JobSearchEvents",
                column: "GeographyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobImpressions");

            migrationBuilder.DropTable(
                name: "JobSearchEvents");
        }
    }
}
