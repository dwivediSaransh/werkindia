using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8118_CandidateCredentialAsset : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CandidateAssets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssetTypeId = table.Column<long>(type: "bigint", nullable: false),
                    OwnershipStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateAssets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateAssets_AssetTypes_AssetTypeId",
                        column: x => x.AssetTypeId,
                        principalTable: "AssetTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CandidateAssets_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CandidateCredentials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateProfileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CredentialTypeId = table.Column<long>(type: "bigint", nullable: false),
                    Issuer = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CredentialNumberEncrypted = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    CredentialNumberHash = table.Column<byte[]>(type: "binary(32)", fixedLength: true, maxLength: 32, nullable: true),
                    MaskedDisplay = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExpiryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateCredentials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateCredentials_CandidateProfiles_CandidateProfileId",
                        column: x => x.CandidateProfileId,
                        principalTable: "CandidateProfiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CandidateCredentials_CredentialTypes_CredentialTypeId",
                        column: x => x.CredentialTypeId,
                        principalTable: "CredentialTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CandidateAssets_AssetTypeId",
                table: "CandidateAssets",
                column: "AssetTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateAssets_OwnershipStatus",
                table: "CandidateAssets",
                column: "OwnershipStatus");

            migrationBuilder.CreateIndex(
                name: "UX_CandidateAssets_Profile_AssetType",
                table: "CandidateAssets",
                columns: new[] { "CandidateProfileId", "AssetTypeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CandidateCredentials_CandidateProfileId",
                table: "CandidateCredentials",
                column: "CandidateProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateCredentials_Eligibility",
                table: "CandidateCredentials",
                columns: new[] { "CredentialTypeId", "VerificationStatus", "ExpiryDate" });

            migrationBuilder.CreateIndex(
                name: "UX_CandidateCredentials_Type_NumberHash",
                table: "CandidateCredentials",
                columns: new[] { "CredentialTypeId", "CredentialNumberHash" },
                unique: true,
                filter: "[CredentialNumberHash] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CandidateAssets");

            migrationBuilder.DropTable(
                name: "CandidateCredentials");
        }
    }
}
