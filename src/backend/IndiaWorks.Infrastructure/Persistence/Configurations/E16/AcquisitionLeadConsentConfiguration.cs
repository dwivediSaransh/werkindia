using IndiaWorks.Domain.E16;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E16;

internal sealed class AcquisitionLeadConsentConfiguration : IEntityTypeConfiguration<AcquisitionLeadConsent>
{
    public void Configure(EntityTypeBuilder<AcquisitionLeadConsent> builder)
    {
        builder.ToTable("AcquisitionLeadConsents", "dbo");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.Purpose)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(x => x.NoticeVersion)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(x => x.Source)
            .HasMaxLength(30);
        builder.Property(x => x.GrantedAt)
            .HasPrecision(3);
        builder.Property(x => x.WithdrawnAt)
            .HasPrecision(3);
        builder.Property(x => x.ExpiresAt)
            .HasPrecision(3);
        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);
        builder.Property(x => x.UpdatedAt)
            .HasPrecision(3);

        builder.HasOne<AcquisitionLead>()
            .WithMany()
            .HasForeignKey(x => x.LeadId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.LeadId, x.Purpose, x.NoticeVersion })
            .IsUnique()
            .HasDatabaseName("UX_AcquisitionLeadConsents_Lead_Purpose_NoticeVersion");
        builder.HasIndex(x => new { x.Purpose, x.Status })
            .HasDatabaseName("IX_AcquisitionLeadConsents_Purpose_Status");
        builder.HasIndex(x => x.ExpiresAt)
            .HasDatabaseName("IX_AcquisitionLeadConsents_ExpiresAt");

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "CK_AcquisitionLeadConsents_Purpose",
                "[Purpose] IN ('Marketing','FollowUp')");
            t.HasCheckConstraint(
                "CK_AcquisitionLeadConsents_Status",
                "[Status] IN ('Pending','Granted','Withdrawn','Expired')");
            t.HasCheckConstraint(
                "CK_AcquisitionLeadConsents_GrantedAt",
                "[Status] <> 'Granted' OR [GrantedAt] IS NOT NULL");
            t.HasCheckConstraint(
                "CK_AcquisitionLeadConsents_WithdrawnAt",
                "[Status] <> 'Withdrawn' OR [WithdrawnAt] IS NOT NULL");
            t.HasCheckConstraint(
                "CK_AcquisitionLeadConsents_GrantedBeforeWithdrawn",
                "[GrantedAt] IS NULL OR [WithdrawnAt] IS NULL OR [WithdrawnAt] >= [GrantedAt]");
            t.HasCheckConstraint(
                "CK_AcquisitionLeadConsents_ExpiryAfterGrant",
                "[GrantedAt] IS NULL OR [ExpiresAt] IS NULL OR [ExpiresAt] > [GrantedAt]");
        });
    }
}
