using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddJobSearchFamilyWorkContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "WorkContextId",
                table: "JobSearchProjections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkContextName",
                table: "JobSearchProjections",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_JobFamilyId",
                table: "JobSearchProjections",
                column: "JobFamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_JobSearchProjections_WorkContextId",
                table: "JobSearchProjections",
                column: "WorkContextId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JobSearchProjections_JobFamilyId",
                table: "JobSearchProjections");

            migrationBuilder.DropIndex(
                name: "IX_JobSearchProjections_WorkContextId",
                table: "JobSearchProjections");

            migrationBuilder.DropColumn(
                name: "WorkContextId",
                table: "JobSearchProjections");

            migrationBuilder.DropColumn(
                name: "WorkContextName",
                table: "JobSearchProjections");
        }
    }
}
