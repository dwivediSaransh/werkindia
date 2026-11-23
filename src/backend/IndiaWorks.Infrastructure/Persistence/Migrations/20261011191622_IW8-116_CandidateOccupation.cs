using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8116_CandidateOccupation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CandidateOccupations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<long>(type: "bigint", nullable: false),
                    SpecialisationId = table.Column<long>(type: "bigint", nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ExperienceMonths = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateOccupations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateOccupations_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CandidateOccupations_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateOccupations_Specialisations_SpecialisationId",
                        column: x => x.SpecialisationId,
                        principalTable: "Specialisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateOccupations_Profile_IsPrimary",
                table: "CandidateOccupations",
                columns: new[] { "CandidateProfileId", "IsPrimary" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateOccupations_RoleId",
                table: "CandidateOccupations",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateOccupations_SpecialisationId",
                table: "CandidateOccupations",
                column: "SpecialisationId");

            migrationBuilder.CreateIndex(
                name: "UX_CandidateOccupations_Profile_Primary",
                table: "CandidateOccupations",
                column: "CandidateProfileId",
                unique: true,
                filter: "[IsPrimary] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_CandidateOccupations_Profile_Role_NoSpec",
                table: "CandidateOccupations",
                columns: new[] { "CandidateProfileId", "RoleId" },
                unique: true,
                filter: "[SpecialisationId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_CandidateOccupations_Profile_Role_Spec",
                table: "CandidateOccupations",
                columns: new[] { "CandidateProfileId", "RoleId", "SpecialisationId" },
                unique: true,
                filter: "[SpecialisationId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateOccupations");
        }
    }
}
