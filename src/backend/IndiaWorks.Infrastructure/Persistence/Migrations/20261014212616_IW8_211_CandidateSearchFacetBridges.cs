using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_211_CandidateSearchFacetBridges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CandidateSearchCredentialBridges",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CredentialTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CredentialTypeName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsVerified = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSearchCredentialBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateSearchCredentialBridges_CandidateSearchProjections_CandidateSearchProjectionId",
                        column: x => x.CandidateSearchProjectionId,
                        principalSchema: "dbo",
                        principalTable: "CandidateSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateSearchGeographyBridges",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GeographyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    State = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    District = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Pincode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSearchGeographyBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateSearchGeographyBridges_CandidateSearchProjections_CandidateSearchProjectionId",
                        column: x => x.CandidateSearchProjectionId,
                        principalSchema: "dbo",
                        principalTable: "CandidateSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateSearchLanguageBridges",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LanguageCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LanguageName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Proficiency = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSearchLanguageBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateSearchLanguageBridges_CandidateSearchProjections_CandidateSearchProjectionId",
                        column: x => x.CandidateSearchProjectionId,
                        principalSchema: "dbo",
                        principalTable: "CandidateSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateSearchRoleBridges",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SpecialisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SpecialisationName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSearchRoleBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateSearchRoleBridges_CandidateSearchProjections_CandidateSearchProjectionId",
                        column: x => x.CandidateSearchProjectionId,
                        principalSchema: "dbo",
                        principalTable: "CandidateSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateSearchSkillBridges",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SkillId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SkillName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSearchSkillBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateSearchSkillBridges_CandidateSearchProjections_CandidateSearchProjectionId",
                        column: x => x.CandidateSearchProjectionId,
                        principalSchema: "dbo",
                        principalTable: "CandidateSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateSearchWorkPreferenceBridges",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WorkMode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EngagementMode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateSearchWorkPreferenceBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateSearchWorkPreferenceBridges_CandidateSearchProjections_CandidateSearchProjectionId",
                        column: x => x.CandidateSearchProjectionId,
                        principalSchema: "dbo",
                        principalTable: "CandidateSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchCredentialBridges_CandidateSearchProjectionId",
                schema: "dbo",
                table: "CandidateSearchCredentialBridges",
                column: "CandidateSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchCredentialBridges_CredentialTypeId",
                schema: "dbo",
                table: "CandidateSearchCredentialBridges",
                column: "CredentialTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchCredentialBridges_CredentialTypeId_CandidateSearchProjectionId",
                schema: "dbo",
                table: "CandidateSearchCredentialBridges",
                columns: new[] { "CredentialTypeId", "CandidateSearchProjectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchGeographyBridges_CandidateSearchProjectionId",
                schema: "dbo",
                table: "CandidateSearchGeographyBridges",
                column: "CandidateSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchGeographyBridges_City_State",
                schema: "dbo",
                table: "CandidateSearchGeographyBridges",
                columns: new[] { "City", "State" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchGeographyBridges_GeographyId",
                schema: "dbo",
                table: "CandidateSearchGeographyBridges",
                column: "GeographyId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchLanguageBridges_CandidateSearchProjectionId",
                schema: "dbo",
                table: "CandidateSearchLanguageBridges",
                column: "CandidateSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchLanguageBridges_LanguageCode",
                schema: "dbo",
                table: "CandidateSearchLanguageBridges",
                column: "LanguageCode");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchLanguageBridges_LanguageCode_CandidateSearchProjectionId",
                schema: "dbo",
                table: "CandidateSearchLanguageBridges",
                columns: new[] { "LanguageCode", "CandidateSearchProjectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchRoleBridges_CandidateSearchProjectionId",
                schema: "dbo",
                table: "CandidateSearchRoleBridges",
                column: "CandidateSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchRoleBridges_RoleId",
                schema: "dbo",
                table: "CandidateSearchRoleBridges",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchRoleBridges_SpecialisationId",
                schema: "dbo",
                table: "CandidateSearchRoleBridges",
                column: "SpecialisationId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchSkillBridges_CandidateSearchProjectionId",
                schema: "dbo",
                table: "CandidateSearchSkillBridges",
                column: "CandidateSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchSkillBridges_SkillId",
                schema: "dbo",
                table: "CandidateSearchSkillBridges",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchSkillBridges_SkillId_CandidateSearchProjectionId",
                schema: "dbo",
                table: "CandidateSearchSkillBridges",
                columns: new[] { "SkillId", "CandidateSearchProjectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchWorkPreferenceBridges_CandidateSearchProjectionId",
                schema: "dbo",
                table: "CandidateSearchWorkPreferenceBridges",
                column: "CandidateSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchWorkPreferenceBridges_EngagementMode",
                schema: "dbo",
                table: "CandidateSearchWorkPreferenceBridges",
                column: "EngagementMode");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateSearchWorkPreferenceBridges_WorkMode",
                schema: "dbo",
                table: "CandidateSearchWorkPreferenceBridges",
                column: "WorkMode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateSearchCredentialBridges",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateSearchGeographyBridges",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateSearchLanguageBridges",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateSearchRoleBridges",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateSearchSkillBridges",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CandidateSearchWorkPreferenceBridges",
                schema: "dbo");
        }
    }
}
