using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E07;

internal sealed class JobSearchSkillBridgeConfiguration : IEntityTypeConfiguration<JobSearchSkillBridge>
{
    public void Configure(EntityTypeBuilder<JobSearchSkillBridge> builder)
    {
        builder.ToTable("JobSearchSkillBridges");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.JobSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.SkillId)
            .IsRequired();

        builder.Property(x => x.SkillName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.IsRequired)
            .IsRequired();

        builder.HasOne(x => x.JobSearchProjection)
            .WithMany(x => x.Skills)
            .HasForeignKey(x => x.JobSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.SkillId);
        builder.HasIndex(x => new { x.SkillId, x.JobSearchProjectionId });
    }
}

internal sealed class JobSearchLanguageBridgeConfiguration : IEntityTypeConfiguration<JobSearchLanguageBridge>
{
    public void Configure(EntityTypeBuilder<JobSearchLanguageBridge> builder)
    {
        builder.ToTable("JobSearchLanguageBridges");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.JobSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.LanguageCode)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(x => x.LanguageName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.MinProficiency)
            .HasMaxLength(30);

        builder.Property(x => x.IsRequired)
            .IsRequired();

        builder.HasOne(x => x.JobSearchProjection)
            .WithMany(x => x.Languages)
            .HasForeignKey(x => x.JobSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.LanguageCode);
        builder.HasIndex(x => new { x.LanguageCode, x.JobSearchProjectionId });
    }
}

internal sealed class JobSearchCredentialBridgeConfiguration : IEntityTypeConfiguration<JobSearchCredentialBridge>
{
    public void Configure(EntityTypeBuilder<JobSearchCredentialBridge> builder)
    {
        builder.ToTable("JobSearchCredentialBridges");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.JobSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.CredentialTypeId)
            .IsRequired();

        builder.Property(x => x.CredentialTypeName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.IsRequired)
            .IsRequired();

        builder.HasOne(x => x.JobSearchProjection)
            .WithMany(x => x.Credentials)
            .HasForeignKey(x => x.JobSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.CredentialTypeId);
        builder.HasIndex(x => new { x.CredentialTypeId, x.JobSearchProjectionId });
    }
}

internal sealed class JobSearchAssetBridgeConfiguration : IEntityTypeConfiguration<JobSearchAssetBridge>
{
    public void Configure(EntityTypeBuilder<JobSearchAssetBridge> builder)
    {
        builder.ToTable("JobSearchAssetBridges");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.JobSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.AssetTypeId)
            .IsRequired();

        builder.Property(x => x.AssetTypeName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.IsRequired)
            .IsRequired();

        builder.HasOne(x => x.JobSearchProjection)
            .WithMany(x => x.Assets)
            .HasForeignKey(x => x.JobSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.AssetTypeId);
        builder.HasIndex(x => new { x.AssetTypeId, x.JobSearchProjectionId });
    }
}

internal sealed class JobSearchBenefitBridgeConfiguration : IEntityTypeConfiguration<JobSearchBenefitBridge>
{
    public void Configure(EntityTypeBuilder<JobSearchBenefitBridge> builder)
    {
        builder.ToTable("JobSearchBenefitBridges");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.JobSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.BenefitTypeId)
            .IsRequired();

        builder.Property(x => x.BenefitCode)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(x => x.BenefitName)
            .IsRequired()
            .HasMaxLength(150);

        builder.HasOne(x => x.JobSearchProjection)
            .WithMany(x => x.Benefits)
            .HasForeignKey(x => x.JobSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.BenefitTypeId);
        builder.HasIndex(x => x.BenefitCode);
        builder.HasIndex(x => new { x.BenefitCode, x.JobSearchProjectionId });
        builder.HasIndex(x => new { x.BenefitTypeId, x.JobSearchProjectionId });
    }
}

internal sealed class JobSearchGeographyBridgeConfiguration : IEntityTypeConfiguration<JobSearchGeographyBridge>
{
    public void Configure(EntityTypeBuilder<JobSearchGeographyBridge> builder)
    {
        builder.ToTable("JobSearchGeographyBridges");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.JobSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.GeographyId)
            .IsRequired();

        builder.Property(x => x.City)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.State)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Latitude)
            .HasPrecision(9, 6);

        builder.Property(x => x.Longitude)
            .HasPrecision(9, 6);

        builder.Property(x => x.IsPrimary)
            .IsRequired();

        builder.HasOne(x => x.JobSearchProjection)
            .WithMany(x => x.Geographies)
            .HasForeignKey(x => x.JobSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.GeographyId);
        builder.HasIndex(x => new { x.GeographyId, x.JobSearchProjectionId });
    }
}
