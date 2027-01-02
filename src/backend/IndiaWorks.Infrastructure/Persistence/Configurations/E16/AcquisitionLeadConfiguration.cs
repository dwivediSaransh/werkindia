using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E16;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E16;

internal sealed class AcquisitionLeadConfiguration : IEntityTypeConfiguration<AcquisitionLead>
{
    public void Configure(EntityTypeBuilder<AcquisitionLead> builder)
    {
        builder.ToTable("AcquisitionLeads", "dbo");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.LeadType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(x => x.State)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(x => x.Source)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(x => x.MatchStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.SourceAccountId)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(x => x.CampaignId)
            .HasMaxLength(100);
        builder.Property(x => x.ReviewReason)
            .HasMaxLength(100);
        builder.Property(x => x.ContactName)
            .HasMaxLength(200);
        builder.Property(x => x.ContactEmailEncrypted)
            .HasColumnType("nvarchar(max)");
        builder.Property(x => x.ContactPhoneEncrypted)
            .HasColumnType("nvarchar(max)");
        builder.Property(x => x.ContactEmailHash)
            .HasMaxLength(64);
        builder.Property(x => x.ContactPhoneHash)
            .HasMaxLength(64);
        builder.Property(x => x.CountryCode)
            .HasMaxLength(2)
            .IsRequired();
        builder.Property(x => x.AnonymizationReason)
            .HasMaxLength(200);
        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);
        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasPrecision(3);
        builder.Property(x => x.AnonymizedAt)
            .HasPrecision(3);

        builder.HasOne<JobPosting>()
            .WithMany()
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Organisation>()
            .WithMany()
            .HasForeignKey(x => x.OrganisationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CandidateProfile>()
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Geography>()
            .WithMany()
            .HasForeignKey(x => x.GeographyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.SourceAccountId, x.CreatedAt })
            .HasDatabaseName("IX_AcquisitionLeads_SourceAccount_CreatedAt");
        builder.HasIndex(x => new { x.State, x.CreatedAt })
            .HasDatabaseName("IX_AcquisitionLeads_State_CreatedAt");
        builder.HasIndex(x => new { x.CountryCode, x.CreatedAt })
            .HasDatabaseName("IX_AcquisitionLeads_Country_CreatedAt");
        builder.HasIndex(x => x.CandidateProfileId)
            .HasDatabaseName("IX_AcquisitionLeads_CandidateProfileId");
        builder.HasIndex(x => x.OrganisationId)
            .HasDatabaseName("IX_AcquisitionLeads_OrganisationId");
        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_AcquisitionLeads_JobPostingId");
        builder.HasIndex(x => new { x.MatchStatus, x.State })
            .HasDatabaseName("IX_AcquisitionLeads_MatchStatus_State");

        builder.ToTable("AcquisitionLeads", "dbo", t =>
        {
            t.HasCheckConstraint(
                "CK_AcquisitionLeads_LeadType",
                "[LeadType] IN ('CandidateInterest','EmployerEnquiry')");
            t.HasCheckConstraint(
                "CK_AcquisitionLeads_State",
                "[State] IN ('New','Qualified','NeedsReview','Converted','Unsubscribed','Rejected','Anonymized')");
            t.HasCheckConstraint(
                "CK_AcquisitionLeads_Source",
                "[Source] IN ('MetaClickToWhatsApp','MetaInstantForm','GoogleSearch','Direct','Other')");
            t.HasCheckConstraint(
                "CK_AcquisitionLeads_MatchStatus",
                "[MatchStatus] IN ('Unmatched','VerifiedCandidate','VerifiedOrganisation','Ambiguous','ClosedJob')");
            t.HasCheckConstraint(
                "CK_AcquisitionLeads_Country",
                "[CountryCode] LIKE '[A-Z][A-Z]'");
            t.HasCheckConstraint(
                "CK_AcquisitionLeads_VerifiedCandidate",
                "[MatchStatus] <> 'VerifiedCandidate' OR [CandidateProfileId] IS NOT NULL");
            t.HasCheckConstraint(
                "CK_AcquisitionLeads_VerifiedOrganisation",
                "[MatchStatus] <> 'VerifiedOrganisation' OR [OrganisationId] IS NOT NULL");
            t.HasCheckConstraint(
                "CK_AcquisitionLeads_Anonymised",
                "[State] <> 'Anonymized' OR [AnonymizedAt] IS NOT NULL");
            t.HasCheckConstraint(
                "CK_AcquisitionLeads_EmailHashPair",
                "([ContactEmailHash] IS NULL AND [ContactEmailEncrypted] IS NULL) OR ([ContactEmailHash] IS NOT NULL AND [ContactEmailEncrypted] IS NOT NULL)");
            t.HasCheckConstraint(
                "CK_AcquisitionLeads_PhoneHashPair",
                "([ContactPhoneHash] IS NULL AND [ContactPhoneEncrypted] IS NULL) OR ([ContactPhoneHash] IS NOT NULL AND [ContactPhoneEncrypted] IS NOT NULL)");
        });
    }
}
