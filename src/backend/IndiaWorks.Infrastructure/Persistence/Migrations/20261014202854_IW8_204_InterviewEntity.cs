using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_204_InterviewEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Interview",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ScheduledByUserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InterviewType = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    ScheduledStartAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    ScheduledEndAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    TimeZoneId = table.Column<string>(type: "varchar(80)", unicode: false, maxLength: 80, nullable: true),
                    LocationText = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MeetingUrlEncrypted = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    Outcome = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Interview", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Interview_CandidateApplication_CandidateApplicationId",
                        column: x => x.CandidateApplicationId,
                        principalSchema: "dbo",
                        principalTable: "CandidateApplication",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Interview_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Interview_UserAccounts_ScheduledByUserAccountId",
                        column: x => x.ScheduledByUserAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Interview_App_Start",
                schema: "dbo",
                table: "Interview",
                columns: new[] { "CandidateApplicationId", "ScheduledStartAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Interview_Org_Start",
                schema: "dbo",
                table: "Interview",
                columns: new[] { "OrganisationId", "ScheduledStartAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Interview_Org_Status",
                schema: "dbo",
                table: "Interview",
                columns: new[] { "OrganisationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Interview_ScheduledByUserAccountId",
                schema: "dbo",
                table: "Interview",
                column: "ScheduledByUserAccountId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Interview",
                schema: "dbo");
        }
    }
}
