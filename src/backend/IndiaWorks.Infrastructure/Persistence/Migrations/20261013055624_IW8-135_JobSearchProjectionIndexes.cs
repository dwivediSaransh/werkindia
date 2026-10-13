using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8135_JobSearchProjectionIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_Latitude_Longitude",
                table: "JobSearchProjections",
                columns: new[] { "Latitude", "Longitude" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_PrimaryCity",
                table: "JobSearchProjections",
                column: "PrimaryCity");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_Status_LastRefreshedAt",
                table: "JobSearchProjections",
                columns: new[] { "Status", "LastRefreshedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_Status_MinSalary_MaxSalary",
                table: "JobSearchProjections",
                columns: new[] { "Status", "MinSalary", "MaxSalary" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_Status_Urgency",
                table: "JobSearchProjections",
                columns: new[] { "Status", "Urgency" });

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_Status_WorkMode",
                table: "JobSearchProjections",
                columns: new[] { "Status", "WorkMode" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JobSearchProjections_Latitude_Longitude",
                table: "JobSearchProjections");

            migrationBuilder.DropIndex(
                name: "IX_JobSearchProjections_PrimaryCity",
                table: "JobSearchProjections");

            migrationBuilder.DropIndex(
                name: "IX_JobSearchProjections_Status_LastRefreshedAt",
                table: "JobSearchProjections");

            migrationBuilder.DropIndex(
                name: "IX_JobSearchProjections_Status_MinSalary_MaxSalary",
                table: "JobSearchProjections");

            migrationBuilder.DropIndex(
                name: "IX_JobSearchProjections_Status_Urgency",
                table: "JobSearchProjections");

            migrationBuilder.DropIndex(
                name: "IX_JobSearchProjections_Status_WorkMode",
                table: "JobSearchProjections");
        }
    }
}
