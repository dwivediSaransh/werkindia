using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_073_PromotionalPlanVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SubscriptionPlanVersions_PlanId_Interval",
                table: "SubscriptionPlanVersions");

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionPlanVersions_PlanId_Interval",
                table: "SubscriptionPlanVersions",
                columns: new[] { "PlanId", "Interval" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SubscriptionPlanVersions_PlanId_Interval",
                table: "SubscriptionPlanVersions");

            migrationBuilder.CreateIndex(
                name: "IX_SubscriptionPlanVersions_PlanId_Interval",
                table: "SubscriptionPlanVersions",
                columns: new[] { "PlanId", "Interval" },
                unique: true);
        }
    }
}
