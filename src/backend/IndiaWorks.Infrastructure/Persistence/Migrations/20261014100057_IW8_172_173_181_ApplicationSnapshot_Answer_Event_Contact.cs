using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_172_173_181_ApplicationSnapshot_Answer_Event_Contact : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApplicationEvent",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "varchar(40)", unicode: false, maxLength: 40, nullable: false),
                    ActorType = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    ActorUserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DetailsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationEvent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApplicationEvent_CandidateApplication_CandidateApplicationId",
                        column: x => x.CandidateApplicationId,
                        principalSchema: "dbo",
                        principalTable: "CandidateApplication",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationRequirementAnswer",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequirementType = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    RequirementKey = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    AnswerJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EvaluationStatus = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationRequirementAnswer", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApplicationRequirementAnswer_CandidateApplication_CandidateApplicationId",
                        column: x => x.CandidateApplicationId,
                        principalSchema: "dbo",
                        principalTable: "CandidateApplication",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ApplicationSnapshot",
                schema: "dbo",
                columns: table => new
                {
                    CandidateApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    JobSnapshotJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationSnapshot", x => x.CandidateApplicationId);
                    table.ForeignKey(
                        name: "FK_ApplicationSnapshot_CandidateApplication_CandidateApplicationId",
                        column: x => x.CandidateApplicationId,
                        principalSchema: "dbo",
                        principalTable: "CandidateApplication",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateContactEvent",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Channel = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateContactEvent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateContactEvent_CandidateApplication_CandidateApplicationId",
                        column: x => x.CandidateApplicationId,
                        principalSchema: "dbo",
                        principalTable: "CandidateApplication",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CandidateContactEvent_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateContactEvent_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationEvent_App_Time",
                schema: "dbo",
                table: "ApplicationEvent",
                columns: new[] { "CandidateApplicationId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationAnswer_Application",
                schema: "dbo",
                table: "ApplicationRequirementAnswer",
                columns: new[] { "CandidateApplicationId", "RequirementType" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateContact_Candidate_Time",
                schema: "dbo",
                table: "CandidateContactEvent",
                columns: new[] { "CandidateProfileId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateContactEvent_CandidateApplicationId",
                schema: "dbo",
                table: "CandidateContactEvent",
                column: "CandidateApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateContactEvent_JobPostingId",
                schema: "dbo",
                table: "CandidateContactEvent",
                column: "JobPostingId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationEvent",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ApplicationRequirementAnswer",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ApplicationSnapshot",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateContactEvent",
                schema: "dbo");
        }
    }
}
