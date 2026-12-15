using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8228_PromotionIndexesAndConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JobPromotions_JobPostingId",
                table: "JobPromotions");

            migrationBuilder.CreateIndex(
                name: "IX_JobPromotions_JobPostingId_Status_StartDate_EndDate",
                table: "JobPromotions",
                columns: new[] { "JobPostingId", "Status", "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "UQ_JobPromotions_Active_JobPostingId",
                table: "JobPromotions",
                column: "JobPostingId",
                unique: true,
                filter: "[Status] = 'Active'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JobPromotions_JobPostingId_Status_StartDate_EndDate",
                table: "JobPromotions");

            migrationBuilder.DropIndex(
                name: "UQ_JobPromotions_Active_JobPostingId",
                table: "JobPromotions");

            migrationBuilder.CreateIndex(
                name: "IX_JobPromotions_JobPostingId",
                table: "JobPromotions",
                column: "JobPostingId");
        }
    }
}
