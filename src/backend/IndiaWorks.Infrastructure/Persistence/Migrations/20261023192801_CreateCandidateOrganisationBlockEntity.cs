using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateCandidateOrganisationBlockEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CandidateOrganisationBlocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InitiatorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateOrganisationBlocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateOrganisationBlocks_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateOrganisationBlocks_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateOrganisationBlocks_UserAccounts_InitiatorUserId",
                        column: x => x.InitiatorUserId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateOrganisationBlocks_CandidateProfileId",
                table: "CandidateOrganisationBlocks",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateOrganisationBlocks_InitiatorUserId",
                table: "CandidateOrganisationBlocks",
                column: "InitiatorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateOrganisationBlocks_Status",
                table: "CandidateOrganisationBlocks",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UQ_CandidateOrganisationBlocks_OrgId_CandidateProfileId",
                table: "CandidateOrganisationBlocks",
                columns: new[] { "OrganisationId", "CandidateProfileId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateOrganisationBlocks");
        }
    }
}
