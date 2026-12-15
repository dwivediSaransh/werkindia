using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_191_EmployerCandidateRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployerCandidateRelationship",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Stage = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false, defaultValue: "NEW"),
                    Source = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: true),
                    OwnerUserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    FirstInteractionAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    LastInteractionAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    DoNotContact = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    BlockedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployerCandidateRelationship", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployerCandidateRelationship_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EmployerCandidateRelationship_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployerCandidateRelationship_UserAccounts_OwnerUserAccountId",
                        column: x => x.OwnerUserAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmpCandidateRel_Org_Stage",
                schema: "dbo",
                table: "EmployerCandidateRelationship",
                columns: new[] { "OrganisationId", "Stage", "LastInteractionAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployerCandidateRelationship_CandidateProfileId",
                schema: "dbo",
                table: "EmployerCandidateRelationship",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployerCandidateRelationship_OwnerUserAccountId",
                schema: "dbo",
                table: "EmployerCandidateRelationship",
                column: "OwnerUserAccountId");

            migrationBuilder.CreateIndex(
                name: "UQ_EmpCandidateRel",
                schema: "dbo",
                table: "EmployerCandidateRelationship",
                columns: new[] { "OrganisationId", "CandidateProfileId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployerCandidateRelationship",
                schema: "dbo");
        }
    }
}
