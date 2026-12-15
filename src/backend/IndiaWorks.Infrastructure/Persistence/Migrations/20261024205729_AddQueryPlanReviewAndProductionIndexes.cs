using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQueryPlanReviewAndProductionIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "analytics");

            migrationBuilder.CreateTable(
                name: "QueryPlanReviewLogs",
                schema: "analytics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    QueryKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TargetTable = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    EstimatedCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    IndexRecommendation = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    IndexApplied = table.Column<bool>(type: "bit", nullable: false),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QueryPlanReviewLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QueryPlanReviewLogs_Category_ReviewedAt",
                schema: "analytics",
                table: "QueryPlanReviewLogs",
                columns: new[] { "Category", "ReviewedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_QueryPlanReviewLogs_QueryKey",
                schema: "analytics",
                table: "QueryPlanReviewLogs",
                column: "QueryKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QueryPlanReviewLogs",
                schema: "analytics");
        }
    }
}
