using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndiaWorks.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IW8_094_RepairPublicationLocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Additive repair generated from the authoritative EF model. Historical location migration omitted this table.
            migrationBuilder.Sql("""
IF OBJECT_ID(N'[dbo].[JobLocation]', N'U') IS NULL
BEGIN
CREATE TABLE [JobLocation] (
    [Id] uniqueidentifier NOT NULL,
    [JobPostingId] uniqueidentifier NOT NULL,
    [GeographyId] uniqueidentifier NULL,
    [AddressLine1] nvarchar(250) NULL,
    [AddressLine2] nvarchar(250) NULL,
    [PostalCode] nvarchar(12) NULL,
    [Latitude] decimal(9,6) NULL,
    [Longitude] decimal(9,6) NULL,
    [CandidateRadiusKm] decimal(8,2) NULL,
    [IsPrimary] bit NOT NULL DEFAULT CAST(0 AS bit),
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_JobLocation] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_JobLocation_Geographies_GeographyId] FOREIGN KEY ([GeographyId]) REFERENCES [Geographies] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_JobLocation_JobPostings_JobPostingId] FOREIGN KEY ([JobPostingId]) REFERENCES [JobPostings] ([Id]) ON DELETE CASCADE
);

END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'[dbo].[JobLocation]') AND name=N'IX_JobLocations_GeographyId')
BEGIN
CREATE INDEX [IX_JobLocations_GeographyId] ON [JobLocation] ([GeographyId]);

END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'[dbo].[JobLocation]') AND name=N'IX_JobLocations_JobPostingId')
BEGIN
CREATE INDEX [IX_JobLocations_JobPostingId] ON [JobLocation] ([JobPostingId]);

END;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'[dbo].[JobLocation]') AND name=N'IX_JobLocations_JobPostingId_IsPrimary')
BEGIN
CREATE INDEX [IX_JobLocations_JobPostingId_IsPrimary] ON [JobLocation] ([JobPostingId], [IsPrimary]);

END;

""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Deliberately retain authored locations during rollback.
        }
    }
}
