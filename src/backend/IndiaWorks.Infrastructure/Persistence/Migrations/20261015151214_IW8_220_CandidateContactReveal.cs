using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_220_CandidateContactReveal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CandidateContactReveal",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployerUserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EntitlementUsageEventId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RevealScope = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false, defaultValue: "PHONE_EMAIL"),
                    Reason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, defaultValue: "RECRUITMENT_OUTREACH"),
                    IdempotencyKey = table.Column<string>(type: "varchar(120)", unicode: false, maxLength: 120, nullable: false),
                    RevealedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateContactReveal", x => x.Id);
                    table.CheckConstraint("CK_CandidateContactReveal_RevealScope", "[RevealScope] IN ('PHONE_EMAIL','PHONE_ONLY','EMAIL_ONLY')");
                    table.ForeignKey(
                        name: "FK_CandidateContactReveal_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateContactReveal_EntitlementUsageEvents_EntitlementUsageEventId",
                        column: x => x.EntitlementUsageEventId,
                        principalTable: "EntitlementUsageEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateContactReveal_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateContactReveal_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateContactReveal_UserAccounts_EmployerUserAccountId",
                        column: x => x.EmployerUserAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateContactReveal_CandidateProfileId",
                schema: "dbo",
                table: "CandidateContactReveal",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateContactReveal_EmployerUserAccountId",
                schema: "dbo",
                table: "CandidateContactReveal",
                column: "EmployerUserAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateContactReveal_EntitlementUsageEventId",
                schema: "dbo",
                table: "CandidateContactReveal",
                column: "EntitlementUsageEventId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateContactReveal_JobPostingId",
                schema: "dbo",
                table: "CandidateContactReveal",
                column: "JobPostingId");

            migrationBuilder.CreateIndex(
                name: "IX_Reveal_Org_Candidate",
                schema: "dbo",
                table: "CandidateContactReveal",
                columns: new[] { "OrganisationId", "CandidateProfileId" });

            migrationBuilder.CreateIndex(
                name: "IX_Reveal_Org_Time",
                schema: "dbo",
                table: "CandidateContactReveal",
                columns: new[] { "OrganisationId", "RevealedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "UQ_Reveal_Idempotency",
                schema: "dbo",
                table: "CandidateContactReveal",
                columns: new[] { "OrganisationId", "IdempotencyKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateContactReveal",
                schema: "dbo");
        }
    }
}
