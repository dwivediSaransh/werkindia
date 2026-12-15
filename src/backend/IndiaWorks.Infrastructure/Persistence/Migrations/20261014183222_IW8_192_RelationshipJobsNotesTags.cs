using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_192_RelationshipJobsNotesTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployerCandidateNote",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployerCandidateRelationshipId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorUserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployerCandidateNote", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployerCandidateNote_EmployerCandidateRelationship_EmployerCandidateRelationshipId",
                        column: x => x.EmployerCandidateRelationshipId,
                        principalSchema: "dbo",
                        principalTable: "EmployerCandidateRelationship",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployerCandidateNote_UserAccounts_AuthorUserAccountId",
                        column: x => x.AuthorUserAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EmployerCandidateRelationshipJob",
                schema: "dbo",
                columns: table => new
                {
                    EmployerCandidateRelationshipId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JobPostingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidateApplicationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LinkedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployerCandidateRelationshipJob", x => new { x.EmployerCandidateRelationshipId, x.JobPostingId });
                    table.ForeignKey(
                        name: "FK_EmployerCandidateRelationshipJob_CandidateApplication_CandidateApplicationId",
                        column: x => x.CandidateApplicationId,
                        principalSchema: "dbo",
                        principalTable: "CandidateApplication",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EmployerCandidateRelationshipJob_EmployerCandidateRelationship_EmployerCandidateRelationshipId",
                        column: x => x.EmployerCandidateRelationshipId,
                        principalSchema: "dbo",
                        principalTable: "EmployerCandidateRelationship",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployerCandidateRelationshipJob_JobPostings_JobPostingId",
                        column: x => x.JobPostingId,
                        principalTable: "JobPostings",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EmployerCandidateTag",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrganisationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployerCandidateTag", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployerCandidateTag_Organisations_OrganisationId",
                        column: x => x.OrganisationId,
                        principalTable: "Organisations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EmployerCandidateTagAssignment",
                schema: "dbo",
                columns: table => new
                {
                    EmployerCandidateRelationshipId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmployerCandidateTagId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedByUserAccountId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployerCandidateTagAssignment", x => new { x.EmployerCandidateRelationshipId, x.EmployerCandidateTagId });
                    table.ForeignKey(
                        name: "FK_EmployerCandidateTagAssignment_EmployerCandidateRelationship_EmployerCandidateRelationshipId",
                        column: x => x.EmployerCandidateRelationshipId,
                        principalSchema: "dbo",
                        principalTable: "EmployerCandidateRelationship",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EmployerCandidateTagAssignment_EmployerCandidateTag_EmployerCandidateTagId",
                        column: x => x.EmployerCandidateTagId,
                        principalSchema: "dbo",
                        principalTable: "EmployerCandidateTag",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EmployerCandidateTagAssignment_UserAccounts_AssignedByUserAccountId",
                        column: x => x.AssignedByUserAccountId,
                        principalTable: "UserAccounts",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployerCandidateNote_AuthorUserAccountId",
                schema: "dbo",
                table: "EmployerCandidateNote",
                column: "AuthorUserAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployerCandidateNote_EmployerCandidateRelationshipId",
                schema: "dbo",
                table: "EmployerCandidateNote",
                column: "EmployerCandidateRelationshipId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployerCandidateRelationshipJob_CandidateApplicationId",
                schema: "dbo",
                table: "EmployerCandidateRelationshipJob",
                column: "CandidateApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployerCandidateRelationshipJob_JobPostingId",
                schema: "dbo",
                table: "EmployerCandidateRelationshipJob",
                column: "JobPostingId");

            migrationBuilder.CreateIndex(
                name: "UQ_EmpCandidateTag",
                schema: "dbo",
                table: "EmployerCandidateTag",
                columns: new[] { "OrganisationId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployerCandidateTagAssignment_AssignedByUserAccountId",
                schema: "dbo",
                table: "EmployerCandidateTagAssignment",
                column: "AssignedByUserAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployerCandidateTagAssignment_EmployerCandidateTagId",
                schema: "dbo",
                table: "EmployerCandidateTagAssignment",
                column: "EmployerCandidateTagId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EmployerCandidateNote",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "EmployerCandidateRelationshipJob",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "EmployerCandidateTagAssignment",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "EmployerCandidateTag",
                schema: "dbo");
        }
    }
}
