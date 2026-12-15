using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E06;

internal sealed class CandidateCredentialConfiguration : IEntityTypeConfiguration<CandidateCredential>
{
    public void Configure(EntityTypeBuilder<CandidateCredential> builder)
    {
        builder.ToTable("CandidateCredentials");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.CredentialTypeId)
            .IsRequired();

        builder.Property(x => x.Issuer)
            .IsRequired(false)
            .HasMaxLength(200);

        // The raw credential number is never stored; only the encrypted value, the
        // duplicate-detection hash and an optional masked display value.
        builder.Property(x => x.CredentialNumberEncrypted)
            .IsRequired(false);

        builder.Property(x => x.CredentialNumberHash)
            .IsRequired(false)
            .HasMaxLength(32)
            .IsFixedLength();

        builder.Property(x => x.MaskedDisplay)
            .IsRequired(false)
            .HasMaxLength(50);

        builder.Property(x => x.IssueDate)
            .IsRequired(false);

        builder.Property(x => x.ExpiryDate)
            .IsRequired(false);

        builder.Property(x => x.VerificationStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.VerifiedAt)
            .IsRequired(false)
            .HasPrecision(3);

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

        builder.HasOne(x => x.CredentialType)
            .WithMany()
            .HasForeignKey(x => x.CredentialTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.CandidateProfileId)
            .HasDatabaseName("IX_CandidateCredentials_CandidateProfileId");

        // Eligibility lookups filter by credential type, verification and expiry.
        builder.HasIndex(x => new { x.CredentialTypeId, x.VerificationStatus, x.ExpiryDate })
            .HasDatabaseName("IX_CandidateCredentials_Eligibility");

        // A credential number may be recorded once per credential type.
        builder.HasIndex(x => new { x.CredentialTypeId, x.CredentialNumberHash })
            .IsUnique()
            .HasFilter("[CredentialNumberHash] IS NOT NULL")
            .HasDatabaseName("UX_CandidateCredentials_Type_NumberHash");
    }
}
