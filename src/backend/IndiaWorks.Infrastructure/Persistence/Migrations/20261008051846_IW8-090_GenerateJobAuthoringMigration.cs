using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8090_GenerateJobAuthoringMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // IW8-090 is a schema checkpoint for job authoring. The concrete E05
            // tables are already introduced by IW8-080 through IW8-089.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // No-op marker migration; do not drop tables owned by earlier stories.
        }
    }
}
