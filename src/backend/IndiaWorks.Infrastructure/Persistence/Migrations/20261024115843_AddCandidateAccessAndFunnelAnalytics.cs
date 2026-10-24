using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCandidateAccessAndFunnelAnalytics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApplicationFunnelEvent",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Stage = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ActorUserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApplicationFunnelEvent", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CandidateAccessEvent",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployerUserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Action = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CorrelationId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateAccessEvent", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationFunnelEvent_CandidateProfileId_OccurredAt",
                schema: "dbo",
                table: "ApplicationFunnelEvent",
                columns: new[] { "CandidateProfileId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationFunnelEvent_JobPostingId_OccurredAt",
                schema: "dbo",
                table: "ApplicationFunnelEvent",
                columns: new[] { "JobPostingId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationFunnelEvent_OrganisationId_OccurredAt",
                schema: "dbo",
                table: "ApplicationFunnelEvent",
                columns: new[] { "OrganisationId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateAccessEvent_CandidateProfileId_OccurredAt",
                schema: "dbo",
                table: "CandidateAccessEvent",
                columns: new[] { "CandidateProfileId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateAccessEvent_OrganisationId_OccurredAt",
                schema: "dbo",
                table: "CandidateAccessEvent",
                columns: new[] { "OrganisationId", "OccurredAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApplicationFunnelEvent",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateAccessEvent",
                schema: "dbo");
        }
    }
}
