using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E13;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E13;

/// <summary>
/// EF mapping for <see cref="CandidateOrganisationBlock"/>.
///
/// Table: CandidateOrganisationBlocks
/// Unique constraint: (OrganisationId, CandidateProfileId)
/// Delete behavior: Restrict on all foreign keys (auditable history, no cascade deletes)
/// </summary>
public sealed class CandidateOrganisationBlockConfiguration : IEntityTypeConfiguration<CandidateOrganisationBlock>
{
    public void Configure(EntityTypeBuilder<CandidateOrganisationBlock> builder)
    {
        builder.ToTable("CandidateOrganisationBlocks");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.OrganisationId)
            .IsRequired();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.InitiatorUserId)
            .IsRequired();

        builder.Property(x => x.Reason)
            .HasMaxLength(CandidateOrganisationBlock.MaxReasonLength)
            .IsRequired(false);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasPrecision(3);

        // Foreign keys - Restrict preserves auditable history; no cascade delete from
        // Organisation, CandidateProfile or UserAccount.
        builder.HasOne(x => x.Organisation)
            .WithMany()
            .HasForeignKey(x => x.OrganisationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.InitiatorUserAccount)
            .WithMany()
            .HasForeignKey(x => x.InitiatorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Unique candidate/organisation safety boundary.
        // One candidate may be blocked by one organisation; one organisation may block
        // one candidate; do not allow duplicates.
        builder.HasIndex(x => new { x.OrganisationId, x.CandidateProfileId })
            .IsUnique()
            .HasDatabaseName("UQ_CandidateOrganisationBlocks_OrgId_CandidateProfileId");

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("IX_CandidateOrganisationBlocks_Status");
    }
}
