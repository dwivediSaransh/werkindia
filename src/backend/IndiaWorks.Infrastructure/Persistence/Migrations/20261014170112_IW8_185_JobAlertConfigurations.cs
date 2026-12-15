using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_185_JobAlertConfigurations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JobAlertSubscription",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SavedJobSearchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FilterJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Channel = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Frequency = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Timezone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Asia/Kolkata"),
                    QuietHoursStart = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    QuietHoursEnd = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: true),
                    Watermark = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    LastDeliveredAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    ConsecutiveFailureCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobAlertSubscription", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobAlertSubscription_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobAlertSubscription_SavedJobSearch_SavedJobSearchId",
                        column: x => x.SavedJobSearchId,
                        principalSchema: "dbo",
                        principalTable: "SavedJobSearch",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateTable(
                name: "JobAlertRun",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobAlertSubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WatermarkFrom = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    WatermarkTo = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    MatchedCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    ErrorCode = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobAlertRun", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobAlertRun_JobAlertSubscription_JobAlertSubscriptionId",
                        column: x => x.JobAlertSubscriptionId,
                        principalSchema: "dbo",
                        principalTable: "JobAlertSubscription",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobAlertDelivery",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobAlertRunId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobAlertSubscriptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Channel = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    DeliveryWindowKey = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    QueuedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    OpenedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    ClickedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobAlertDelivery", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobAlertDelivery_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobAlertDelivery_JobAlertRun_JobAlertRunId",
                        column: x => x.JobAlertRunId,
                        principalSchema: "dbo",
                        principalTable: "JobAlertRun",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobAlertDelivery_JobAlertSubscription_JobAlertSubscriptionId",
                        column: x => x.JobAlertSubscriptionId,
                        principalSchema: "dbo",
                        principalTable: "JobAlertSubscription",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_JobAlertDelivery_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UQ_SavedJobSearch_Candidate_Name",
                schema: "dbo",
                table: "SavedJobSearch",
                columns: new[] { "CandidateProfileId", "Name" },
                unique: true,
                filter: "[Name] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_JobAlertDelivery_Candidate_Time",
                schema: "dbo",
                table: "JobAlertDelivery",
                columns: new[] { "CandidateProfileId", "QueuedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_JobAlertDelivery_JobAlertRunId",
                schema: "dbo",
                table: "JobAlertDelivery",
                column: "JobAlertRunId");

            migrationBuilder.CreateIndex(
                name: "IX_JobAlertDelivery_JobPostingId",
                schema: "dbo",
                table: "JobAlertDelivery",
                column: "JobPostingId");

            migrationBuilder.CreateIndex(
                name: "UQ_JobAlertDelivery_Dedupe",
                schema: "dbo",
                table: "JobAlertDelivery",
                columns: new[] { "JobAlertSubscriptionId", "JobPostingId", "Channel", "DeliveryWindowKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobAlertRun_Alert_Time",
                schema: "dbo",
                table: "JobAlertRun",
                columns: new[] { "JobAlertSubscriptionId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_JobAlert_ActiveChannel",
                schema: "dbo",
                table: "JobAlertSubscription",
                columns: new[] { "IsActive", "Channel", "CandidateProfileId" });

            migrationBuilder.CreateIndex(
                name: "IX_JobAlert_CandidateProfileId",
                schema: "dbo",
                table: "JobAlertSubscription",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_JobAlertSubscription_SavedJobSearchId",
                schema: "dbo",
                table: "JobAlertSubscription",
                column: "SavedJobSearchId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobAlertDelivery",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "JobAlertRun",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "JobAlertSubscription",
                schema: "dbo");

            migrationBuilder.DropIndex(
                name: "UQ_SavedJobSearch_Candidate_Name",
                schema: "dbo",
                table: "SavedJobSearch");
        }
    }
}
