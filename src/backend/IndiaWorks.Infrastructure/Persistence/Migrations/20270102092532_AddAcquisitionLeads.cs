using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAcquisitionLeads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AcquisitionLeads",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeadType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    State = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SourceAccountId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CampaignId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OrganisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MatchStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ReviewReason = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ContactName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ContactEmailEncrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContactPhoneEncrypted = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContactEmailHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ContactPhoneHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CountryCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    GeographyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    AnonymizedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    AnonymizationReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcquisitionLeads", x => x.Id);
                    table.CheckConstraint("CK_AcquisitionLeads_Anonymised", "[State] <> 'Anonymized' OR [AnonymizedAt] IS NOT NULL");
                    table.CheckConstraint("CK_AcquisitionLeads_Country", "[CountryCode] LIKE '[A-Z][A-Z]'");
                    table.CheckConstraint("CK_AcquisitionLeads_EmailHashPair", "([ContactEmailHash] IS NULL AND [ContactEmailEncrypted] IS NULL) OR ([ContactEmailHash] IS NOT NULL AND [ContactEmailEncrypted] IS NOT NULL)");
                    table.CheckConstraint("CK_AcquisitionLeads_LeadType", "[LeadType] IN ('CandidateInterest','EmployerEnquiry')");
                    table.CheckConstraint("CK_AcquisitionLeads_MatchStatus", "[MatchStatus] IN ('Unmatched','VerifiedCandidate','VerifiedOrganisation','Ambiguous','ClosedJob')");
                    table.CheckConstraint("CK_AcquisitionLeads_PhoneHashPair", "([ContactPhoneHash] IS NULL AND [ContactPhoneEncrypted] IS NULL) OR ([ContactPhoneHash] IS NOT NULL AND [ContactPhoneEncrypted] IS NOT NULL)");
                    table.CheckConstraint("CK_AcquisitionLeads_Source", "[Source] IN ('MetaClickToWhatsApp','MetaInstantForm','GoogleSearch','Direct','Other')");
                    table.CheckConstraint("CK_AcquisitionLeads_State", "[State] IN ('New','Qualified','NeedsReview','Converted','Unsubscribed','Rejected','Anonymized')");
                    table.CheckConstraint("CK_AcquisitionLeads_VerifiedCandidate", "[MatchStatus] <> 'VerifiedCandidate' OR [CandidateProfileId] IS NOT NULL");
                    table.CheckConstraint("CK_AcquisitionLeads_VerifiedOrganisation", "[MatchStatus] <> 'VerifiedOrganisation' OR [OrganisationId] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_AcquisitionLeads_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AcquisitionLeads_Geographies_GeographyId",
                        column: x => x.GeographyId,
                        principalTable: "Geographies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AcquisitionLeads_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AcquisitionLeads_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AcquisitionAuditEntries",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeadId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EventType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ActorType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CorrelationId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ErrorCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    AcquisitionLeadId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcquisitionAuditEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AcquisitionAuditEntries_AcquisitionLeads_AcquisitionLeadId",
                        column: x => x.AcquisitionLeadId,
                        principalSchema: "dbo",
                        principalTable: "AcquisitionLeads",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AcquisitionAuditEntries_AcquisitionLeads_LeadId",
                        column: x => x.LeadId,
                        principalSchema: "dbo",
                        principalTable: "AcquisitionLeads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AcquisitionLeadConsents",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeadId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NoticeVersion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GrantedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    WithdrawnAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    AcquisitionLeadId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcquisitionLeadConsents", x => x.Id);
                    table.CheckConstraint("CK_AcquisitionLeadConsents_ExpiryAfterGrant", "[GrantedAt] IS NULL OR [ExpiresAt] IS NULL OR [ExpiresAt] > [GrantedAt]");
                    table.CheckConstraint("CK_AcquisitionLeadConsents_GrantedAt", "[Status] <> 'Granted' OR [GrantedAt] IS NOT NULL");
                    table.CheckConstraint("CK_AcquisitionLeadConsents_GrantedBeforeWithdrawn", "[GrantedAt] IS NULL OR [WithdrawnAt] IS NULL OR [WithdrawnAt] >= [GrantedAt]");
                    table.CheckConstraint("CK_AcquisitionLeadConsents_Purpose", "[Purpose] IN ('Marketing','FollowUp')");
                    table.CheckConstraint("CK_AcquisitionLeadConsents_Status", "[Status] IN ('Pending','Granted','Withdrawn','Expired')");
                    table.CheckConstraint("CK_AcquisitionLeadConsents_WithdrawnAt", "[Status] <> 'Withdrawn' OR [WithdrawnAt] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_AcquisitionLeadConsents_AcquisitionLeads_AcquisitionLeadId",
                        column: x => x.AcquisitionLeadId,
                        principalSchema: "dbo",
                        principalTable: "AcquisitionLeads",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AcquisitionLeadConsents_AcquisitionLeads_LeadId",
                        column: x => x.LeadId,
                        principalSchema: "dbo",
                        principalTable: "AcquisitionLeads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AcquisitionReceipts",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceAccountId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SourceEventId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LeadId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CorrelationId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ReceivedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcquisitionReceipts", x => x.Id);
                    table.CheckConstraint("CK_AcquisitionReceipts_Outcome", "[Outcome] IN ('Processed','Duplicate','NeedsReview','Rejected')");
                    table.ForeignKey(
                        name: "FK_AcquisitionReceipts_AcquisitionLeads_LeadId",
                        column: x => x.LeadId,
                        principalSchema: "dbo",
                        principalTable: "AcquisitionLeads",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionAuditEntries_AcquisitionLeadId",
                schema: "dbo",
                table: "AcquisitionAuditEntries",
                column: "AcquisitionLeadId");

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionAuditEntries_Event_OccurredAt",
                schema: "dbo",
                table: "AcquisitionAuditEntries",
                columns: new[] { "EventType", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionAuditEntries_Lead_OccurredAt",
                schema: "dbo",
                table: "AcquisitionAuditEntries",
                columns: new[] { "LeadId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeadConsents_AcquisitionLeadId",
                schema: "dbo",
                table: "AcquisitionLeadConsents",
                column: "AcquisitionLeadId");

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeadConsents_ExpiresAt",
                schema: "dbo",
                table: "AcquisitionLeadConsents",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeadConsents_Purpose_Status",
                schema: "dbo",
                table: "AcquisitionLeadConsents",
                columns: new[] { "Purpose", "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_AcquisitionLeadConsents_Lead_Purpose_NoticeVersion",
                schema: "dbo",
                table: "AcquisitionLeadConsents",
                columns: new[] { "LeadId", "Purpose", "NoticeVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeads_CandidateProfileId",
                schema: "dbo",
                table: "AcquisitionLeads",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeads_Country_CreatedAt",
                schema: "dbo",
                table: "AcquisitionLeads",
                columns: new[] { "CountryCode", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeads_GeographyId",
                schema: "dbo",
                table: "AcquisitionLeads",
                column: "GeographyId");

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeads_JobPostingId",
                schema: "dbo",
                table: "AcquisitionLeads",
                column: "JobPostingId");

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeads_MatchStatus_State",
                schema: "dbo",
                table: "AcquisitionLeads",
                columns: new[] { "MatchStatus", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeads_OrganisationId",
                schema: "dbo",
                table: "AcquisitionLeads",
                column: "OrganisationId");

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeads_SourceAccount_CreatedAt",
                schema: "dbo",
                table: "AcquisitionLeads",
                columns: new[] { "SourceAccountId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionLeads_State_CreatedAt",
                schema: "dbo",
                table: "AcquisitionLeads",
                columns: new[] { "State", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionReceipts_Lead_ReceivedAt",
                schema: "dbo",
                table: "AcquisitionReceipts",
                columns: new[] { "LeadId", "ReceivedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AcquisitionReceipts_ReceivedAt",
                schema: "dbo",
                table: "AcquisitionReceipts",
                column: "ReceivedAt");

            migrationBuilder.CreateIndex(
                name: "UX_AcquisitionReceipts_SourceAccount_Event",
                schema: "dbo",
                table: "AcquisitionReceipts",
                columns: new[] { "SourceAccountId", "SourceEventId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AcquisitionAuditEntries",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AcquisitionLeadConsents",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AcquisitionReceipts",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "AcquisitionLeads",
                schema: "dbo");
        }
    }
}
