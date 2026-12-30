using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_083_JobRequirementMinimums : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MinMonthsExperience",
                table: "JobSkillRequirements",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MinProficiency",
                table: "JobSkillRequirements",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MinProficiency",
                table: "JobLanguageRequirements",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_JobSkillRequirements_MinMonthsExperience",
                table: "JobSkillRequirements",
                sql: "[MinMonthsExperience] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_JobSkillRequirements_MinMonthsExperience",
                table: "JobSkillRequirements");

            migrationBuilder.DropColumn(
                name: "MinMonthsExperience",
                table: "JobSkillRequirements");

            migrationBuilder.DropColumn(
                name: "MinProficiency",
                table: "JobSkillRequirements");

            migrationBuilder.DropColumn(
                name: "MinProficiency",
                table: "JobLanguageRequirements");
        }
    }
}
