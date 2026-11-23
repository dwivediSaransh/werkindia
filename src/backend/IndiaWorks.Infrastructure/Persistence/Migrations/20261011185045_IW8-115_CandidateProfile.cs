using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8115_CandidateProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CandidateProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ProfileStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VisibilityStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateProfiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrganisationCandidateUnlocks_CandidateProfileId",
                table: "OrganisationCandidateUnlocks",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidatePaywallEvents_CandidateProfileId",
                table: "CandidatePaywallEvents",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateProfiles_ProfileStatus",
                table: "CandidateProfiles",
                column: "ProfileStatus");

            migrationBuilder.CreateIndex(
                name: "UX_CandidateProfiles_UserAccountId",
                table: "CandidateProfiles",
                column: "UserAccountId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CandidatePaywallEvents_CandidateProfiles_CandidateProfileId",
                table: "CandidatePaywallEvents",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrganisationCandidateUnlocks_CandidateProfiles_CandidateProfileId",
                table: "OrganisationCandidateUnlocks",
                column: "CandidateProfileId",
                principalTable: "CandidateProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CandidatePaywallEvents_CandidateProfiles_CandidateProfileId",
                table: "CandidatePaywallEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_OrganisationCandidateUnlocks_CandidateProfiles_CandidateProfileId",
                table: "OrganisationCandidateUnlocks");

            migrationBuilder.DropTable(
                name: "CandidateProfiles");

            migrationBuilder.DropIndex(
                name: "IX_OrganisationCandidateUnlocks_CandidateProfileId",
                table: "OrganisationCandidateUnlocks");

            migrationBuilder.DropIndex(
                name: "IX_CandidatePaywallEvents_CandidateProfileId",
                table: "CandidatePaywallEvents");
        }
    }
}
