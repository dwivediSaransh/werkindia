using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E06;

/// <summary>
/// Explicit EF model configuration for <see cref="CandidateConsent"/>. Consent history is
/// auditable: rows are never rewritten into a parallel table and the cascade delete only applies
/// to the owning candidate profile.
/// </summary>
internal sealed class CandidateConsentConfiguration : IEntityTypeConfiguration<CandidateConsent>
{
    public void Configure(EntityTypeBuilder<CandidateConsent> builder)
    {
        builder.ToTable("CandidateConsents", table =>
        {
            // Only the approved purposes and lifecycle statuses may be persisted, so an unknown
            // enum value fails closed at the database boundary instead of silently persisting.
            table.HasCheckConstraint(
                "CK_CandidateConsents_Purpose",
                "[Purpose] IN ('JobApplicationProcessing','EmployerContact','TalentPoolDiscovery','WhatsAppJobAlerts','IdentityVerification')");
            table.HasCheckConstraint(
                "CK_CandidateConsents_Status",
                "[Status] IN ('Pending','Granted','Withdrawn','Expired')");

            // A granted consent must carry a grant timestamp, and a withdrawn consent must carry a
            // withdrawal timestamp, so an inconsistent lifecycle cannot be persisted.
            table.HasCheckConstraint(
                "CK_CandidateConsents_GrantedAt",
                "[Status] <> 'Granted' OR [GrantedAt] IS NOT NULL");
            table.HasCheckConstraint(
                "CK_CandidateConsents_WithdrawnAt",
                "[Status] <> 'Withdrawn' OR [WithdrawnAt] IS NOT NULL");
            table.HasCheckConstraint(
                "CK_CandidateConsents_GrantedBeforeWithdrawn",
                "[GrantedAt] IS NULL OR [WithdrawnAt] IS NULL OR [WithdrawnAt] >= [GrantedAt]");
            table.HasCheckConstraint(
                "CK_CandidateConsents_ExpiryAfterGrant",
                "[GrantedAt] IS NULL OR [ExpiresAt] IS NULL OR [ExpiresAt] > [GrantedAt]");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.Purpose)
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(x => x.NoticeVersion)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.GrantedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.Property(x => x.WithdrawnAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.Property(x => x.ExpiresAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.Property(x => x.Source)
            .HasMaxLength(30)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        // A candidate holds at most one consent record per purpose and privacy notice version.
        builder.HasIndex(x => new { x.CandidateProfileId, x.Purpose, x.NoticeVersion })
            .IsUnique()
            .HasDatabaseName("UX_CandidateConsents_Profile_Purpose_NoticeVersion");

        // Supports purpose-scoped consent lookups used before commercial entitlement checks.
        builder.HasIndex(x => new { x.Purpose, x.Status })
            .HasDatabaseName("IX_CandidateConsents_Purpose_Status");

        builder.HasIndex(x => x.ExpiresAt)
            .HasDatabaseName("IX_CandidateConsents_ExpiresAt");
    }
}
