using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8120_CandidateConsentDiscoverability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DiscoverabilityStatus",
                table: "CandidateProfiles",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "AppliedJobsOnly");

            migrationBuilder.CreateTable(
                name: "CandidateConsents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NoticeVersion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    WithdrawnAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateConsents", x => x.Id);
                    table.CheckConstraint("CK_CandidateConsents_ExpiryAfterGrant", "[GrantedAt] IS NULL OR [ExpiresAt] IS NULL OR [ExpiresAt] > [GrantedAt]");
                    table.CheckConstraint("CK_CandidateConsents_GrantedAt", "[Status] <> 'Granted' OR [GrantedAt] IS NOT NULL");
                    table.CheckConstraint("CK_CandidateConsents_GrantedBeforeWithdrawn", "[GrantedAt] IS NULL OR [WithdrawnAt] IS NULL OR [WithdrawnAt] >= [GrantedAt]");
                    table.CheckConstraint("CK_CandidateConsents_Purpose", "[Purpose] IN ('JobApplicationProcessing','EmployerContact','TalentPoolDiscovery','WhatsAppJobAlerts','IdentityVerification')");
                    table.CheckConstraint("CK_CandidateConsents_Status", "[Status] IN ('Pending','Granted','Withdrawn','Expired')");
                    table.CheckConstraint("CK_CandidateConsents_WithdrawnAt", "[Status] <> 'Withdrawn' OR [WithdrawnAt] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_CandidateConsents_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateProfiles_DiscoverabilityStatus",
                table: "CandidateProfiles",
                column: "DiscoverabilityStatus");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CandidateProfiles_DiscoverabilityStatus",
                table: "CandidateProfiles",
                sql: "[DiscoverabilityStatus] IN ('Private','AppliedJobsOnly','SearchableVerifiedEmployers')");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateConsents_ExpiresAt",
                table: "CandidateConsents",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateConsents_Purpose_Status",
                table: "CandidateConsents",
                columns: new[] { "Purpose", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_CandidateConsents_Profile_Purpose_NoticeVersion",
                table: "CandidateConsents",
                columns: new[] { "CandidateProfileId", "Purpose", "NoticeVersion" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateConsents");

            migrationBuilder.DropIndex(
                name: "IX_CandidateProfiles_DiscoverabilityStatus",
                table: "CandidateProfiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CandidateProfiles_DiscoverabilityStatus",
                table: "CandidateProfiles");

            migrationBuilder.DropColumn(
                name: "DiscoverabilityStatus",
                table: "CandidateProfiles");
        }
    }
}
