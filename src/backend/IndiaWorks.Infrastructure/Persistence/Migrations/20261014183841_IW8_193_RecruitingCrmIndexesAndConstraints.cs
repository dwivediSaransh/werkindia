using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_193_RecruitingCrmIndexesAndConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmployerCandidateNote_EmployerCandidateRelationshipId",
                schema: "dbo",
                table: "EmployerCandidateNote");

            migrationBuilder.CreateIndex(
                name: "IX_EmpCandidateRel_Org_LastInteraction",
                schema: "dbo",
                table: "EmployerCandidateRelationship",
                columns: new[] { "OrganisationId", "LastInteractionAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EmpCandidateRel_Org_Owner",
                schema: "dbo",
                table: "EmployerCandidateRelationship",
                columns: new[] { "OrganisationId", "OwnerUserAccountId", "LastInteractionAt" });

            migrationBuilder.CreateIndex(
                name: "IX_EmpCandidateNote_Rel_Created",
                schema: "dbo",
                table: "EmployerCandidateNote",
                columns: new[] { "EmployerCandidateRelationshipId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmpCandidateRel_Org_LastInteraction",
                schema: "dbo",
                table: "EmployerCandidateRelationship");

            migrationBuilder.DropIndex(
                name: "IX_EmpCandidateRel_Org_Owner",
                schema: "dbo",
                table: "EmployerCandidateRelationship");

            migrationBuilder.DropIndex(
                name: "IX_EmpCandidateNote_Rel_Created",
                schema: "dbo",
                table: "EmployerCandidateNote");

            migrationBuilder.CreateIndex(
                name: "IX_EmployerCandidateNote_EmployerCandidateRelationshipId",
                schema: "dbo",
                table: "EmployerCandidateNote",
                column: "EmployerCandidateRelationshipId");
        }
    }
}
