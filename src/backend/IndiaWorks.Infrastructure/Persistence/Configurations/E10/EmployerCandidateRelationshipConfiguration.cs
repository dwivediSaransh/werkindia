using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E10;

public sealed class EmployerCandidateRelationshipConfiguration : IEntityTypeConfiguration<EmployerCandidateRelationship>
{
    public void Configure(EntityTypeBuilder<EmployerCandidateRelationship> builder)
    {
        builder.ToTable("EmployerCandidateRelationship", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganisationId)
            .IsRequired();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.Stage)
            .IsRequired()
            .HasMaxLength(30)
            .IsUnicode(false)
            .HasDefaultValue(RelationshipStage.New);

        builder.Property(x => x.Source)
            .HasMaxLength(30)
            .IsUnicode(false);

        builder.Property(x => x.OwnerUserAccountId);

        builder.Property(x => x.FirstInteractionAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.LastInteractionAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.DoNotContact)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.BlockedAt)
            .HasPrecision(3);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.RowVersion)
            .IsRowVersion();

        // Foreign keys
        builder.HasOne(x => x.Organisation)
            .WithMany()
            .HasForeignKey(x => x.OrganisationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Prevent multiple cascade paths in SQL Server between Organisation and CandidateProfile
        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.OwnerUserAccount)
            .WithMany()
            .HasForeignKey(x => x.OwnerUserAccountId)
            .OnDelete(DeleteBehavior.SetNull);

        // Indexes & Constraints
        builder.HasIndex(x => new { x.OrganisationId, x.CandidateProfileId })
            .IsUnique()
            .HasDatabaseName("UQ_EmpCandidateRel");

        builder.HasIndex(x => new { x.OrganisationId, x.Stage, x.LastInteractionAt })
            .HasDatabaseName("IX_EmpCandidateRel_Org_Stage");

        builder.HasIndex(x => new { x.OrganisationId, x.OwnerUserAccountId, x.LastInteractionAt })
            .HasDatabaseName("IX_EmpCandidateRel_Org_Owner");

        builder.HasIndex(x => new { x.OrganisationId, x.LastInteractionAt })
            .HasDatabaseName("IX_EmpCandidateRel_Org_LastInteraction");
    }
}
