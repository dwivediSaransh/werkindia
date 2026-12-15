using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_090_RepairMissingJobRoleTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Generated from the current EF relational model. The historical role migration was empty.
            migrationBuilder.Sql("""
CREATE TABLE [JobPostingRole] (
    [JobPostingId] uniqueidentifier NOT NULL,
    [RoleId] bigint NOT NULL,
    [SpecialisationId] bigint NULL,
    [WorkContextId] bigint NULL,
    CONSTRAINT [PK_JobPostingRole] PRIMARY KEY ([JobPostingId], [RoleId]),
    CONSTRAINT [FK_JobPostingRole_JobPostings_JobPostingId] FOREIGN KEY ([JobPostingId]) REFERENCES [JobPostings] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_JobPostingRole_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_JobPostingRole_Specialisations_SpecialisationId] FOREIGN KEY ([SpecialisationId]) REFERENCES [Specialisations] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_JobPostingRole_WorkContexts_WorkContextId] FOREIGN KEY ([WorkContextId]) REFERENCES [WorkContexts] ([Id]) ON DELETE NO ACTION
);

CREATE INDEX [IX_JobPostingRole_RoleId] ON [JobPostingRole] ([RoleId]);

CREATE INDEX [IX_JobPostingRole_SpecialisationId] ON [JobPostingRole] ([SpecialisationId]);

CREATE INDEX [IX_JobPostingRole_WorkContextId] ON [JobPostingRole] ([WorkContextId]);
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "JobPostingRole");
        }
    }
}
