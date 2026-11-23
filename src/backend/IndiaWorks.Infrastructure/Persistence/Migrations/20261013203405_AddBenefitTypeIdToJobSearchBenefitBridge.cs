using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBenefitTypeIdToJobSearchBenefitBridge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BenefitTypeId",
                table: "JobSearchBenefitBridges",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchBenefitBridges_BenefitTypeId",
                table: "JobSearchBenefitBridges",
                column: "BenefitTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchBenefitBridges_BenefitTypeId_JobSearchProjectionId",
                table: "JobSearchBenefitBridges",
                columns: new[] { "BenefitTypeId", "JobSearchProjectionId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JobSearchBenefitBridges_BenefitTypeId",
                table: "JobSearchBenefitBridges");

            migrationBuilder.DropIndex(
                name: "IX_JobSearchBenefitBridges_BenefitTypeId_JobSearchProjectionId",
                table: "JobSearchBenefitBridges");

            migrationBuilder.DropColumn(
                name: "BenefitTypeId",
                table: "JobSearchBenefitBridges");
        }
    }
}
