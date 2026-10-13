using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8134_JobSearchFacetBridges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "JobSearchAssetBridges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssetTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssetTypeName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSearchAssetBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobSearchAssetBridges_JobSearchProjections_JobSearchProjectionId",
                        column: x => x.JobSearchProjectionId,
                        principalTable: "JobSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobSearchBenefitBridges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BenefitCode = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    BenefitName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSearchBenefitBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobSearchBenefitBridges_JobSearchProjections_JobSearchProjectionId",
                        column: x => x.JobSearchProjectionId,
                        principalTable: "JobSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobSearchCredentialBridges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CredentialTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CredentialTypeName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSearchCredentialBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobSearchCredentialBridges_JobSearchProjections_JobSearchProjectionId",
                        column: x => x.JobSearchProjectionId,
                        principalTable: "JobSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobSearchGeographyBridges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GeographyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    City = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    State = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSearchGeographyBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobSearchGeographyBridges_JobSearchProjections_JobSearchProjectionId",
                        column: x => x.JobSearchProjectionId,
                        principalTable: "JobSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobSearchLanguageBridges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LanguageCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LanguageName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MinProficiency = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSearchLanguageBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobSearchLanguageBridges_JobSearchProjections_JobSearchProjectionId",
                        column: x => x.JobSearchProjectionId,
                        principalTable: "JobSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JobSearchSkillBridges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobSearchProjectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SkillId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SkillName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobSearchSkillBridges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JobSearchSkillBridges_JobSearchProjections_JobSearchProjectionId",
                        column: x => x.JobSearchProjectionId,
                        principalTable: "JobSearchProjections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchAssetBridges_AssetTypeId",
                table: "JobSearchAssetBridges",
                column: "AssetTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchAssetBridges_AssetTypeId_JobSearchProjectionId",
                table: "JobSearchAssetBridges",
                columns: new[] { "AssetTypeId", "JobSearchProjectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchAssetBridges_JobSearchProjectionId",
                table: "JobSearchAssetBridges",
                column: "JobSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchBenefitBridges_BenefitCode",
                table: "JobSearchBenefitBridges",
                column: "BenefitCode");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchBenefitBridges_BenefitCode_JobSearchProjectionId",
                table: "JobSearchBenefitBridges",
                columns: new[] { "BenefitCode", "JobSearchProjectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchBenefitBridges_JobSearchProjectionId",
                table: "JobSearchBenefitBridges",
                column: "JobSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchCredentialBridges_CredentialTypeId",
                table: "JobSearchCredentialBridges",
                column: "CredentialTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchCredentialBridges_CredentialTypeId_JobSearchProjectionId",
                table: "JobSearchCredentialBridges",
                columns: new[] { "CredentialTypeId", "JobSearchProjectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchCredentialBridges_JobSearchProjectionId",
                table: "JobSearchCredentialBridges",
                column: "JobSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchGeographyBridges_GeographyId",
                table: "JobSearchGeographyBridges",
                column: "GeographyId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchGeographyBridges_GeographyId_JobSearchProjectionId",
                table: "JobSearchGeographyBridges",
                columns: new[] { "GeographyId", "JobSearchProjectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchGeographyBridges_JobSearchProjectionId",
                table: "JobSearchGeographyBridges",
                column: "JobSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchLanguageBridges_JobSearchProjectionId",
                table: "JobSearchLanguageBridges",
                column: "JobSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchLanguageBridges_LanguageCode",
                table: "JobSearchLanguageBridges",
                column: "LanguageCode");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchLanguageBridges_LanguageCode_JobSearchProjectionId",
                table: "JobSearchLanguageBridges",
                columns: new[] { "LanguageCode", "JobSearchProjectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchSkillBridges_JobSearchProjectionId",
                table: "JobSearchSkillBridges",
                column: "JobSearchProjectionId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchSkillBridges_SkillId",
                table: "JobSearchSkillBridges",
                column: "SkillId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchSkillBridges_SkillId_JobSearchProjectionId",
                table: "JobSearchSkillBridges",
                columns: new[] { "SkillId", "JobSearchProjectionId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "JobSearchAssetBridges");

            migrationBuilder.DropTable(
                name: "JobSearchBenefitBridges");

            migrationBuilder.DropTable(
                name: "JobSearchCredentialBridges");

            migrationBuilder.DropTable(
                name: "JobSearchGeographyBridges");

            migrationBuilder.DropTable(
                name: "JobSearchLanguageBridges");

            migrationBuilder.DropTable(
                name: "JobSearchSkillBridges");
        }
    }
}
