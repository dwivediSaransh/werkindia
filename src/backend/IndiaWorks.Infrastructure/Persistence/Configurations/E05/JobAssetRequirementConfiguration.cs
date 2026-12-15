using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobAssetRequirementConfiguration : IEntityTypeConfiguration<JobAssetRequirement>
{
    public void Configure(EntityTypeBuilder<JobAssetRequirement> builder)
    {
        builder.ToTable("JobAssetRequirements");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.AssetTypeId)
            .IsRequired();

        builder.Property(x => x.Level)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ApplicationGate)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobAssetRequirements)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.AssetType)
            .WithMany()
            .HasForeignKey(x => x.AssetTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobAssetRequirements_JobPostingId");

        builder.HasIndex(x => x.AssetTypeId)
            .HasDatabaseName("IX_JobAssetRequirements_AssetTypeId");
    }
}
