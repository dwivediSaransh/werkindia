using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E06;

internal sealed class CandidateAssetConfiguration : IEntityTypeConfiguration<CandidateAsset>
{
    public void Configure(EntityTypeBuilder<CandidateAsset> builder)
    {
        builder.ToTable("CandidateAssets");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.AssetTypeId)
            .IsRequired();

        builder.Property(x => x.OwnershipStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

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

        builder.HasOne(x => x.AssetType)
            .WithMany()
            .HasForeignKey(x => x.AssetTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // A candidate records a given asset type at most once; ownership and access are
        // expressed through OwnershipStatus on that single record.
        builder.HasIndex(x => new { x.CandidateProfileId, x.AssetTypeId })
            .IsUnique()
            .HasDatabaseName("UX_CandidateAssets_Profile_AssetType");

        builder.HasIndex(x => x.AssetTypeId)
            .HasDatabaseName("IX_CandidateAssets_AssetTypeId");

        builder.HasIndex(x => x.OwnershipStatus)
            .HasDatabaseName("IX_CandidateAssets_OwnershipStatus");
    }
}
