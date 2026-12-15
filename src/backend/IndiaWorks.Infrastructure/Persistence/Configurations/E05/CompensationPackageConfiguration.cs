using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class CompensationPackageConfiguration : IEntityTypeConfiguration<CompensationPackage>
{
    public void Configure(EntityTypeBuilder<CompensationPackage> builder)
    {
        builder.ToTable("CompensationPackages");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.Currency)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(3);

        builder.Property(x => x.PayFrequency)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.FixedGrossAmount)
            .IsRequired(false)
            .HasPrecision(18, 2);

        builder.Property(x => x.GrossMinAmount)
            .IsRequired(false)
            .HasPrecision(18, 2);

        builder.Property(x => x.GrossMaxAmount)
            .IsRequired(false)
            .HasPrecision(18, 2);

        builder.Property(x => x.InHandAmount)
            .IsRequired(false)
            .HasPrecision(18, 2);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.JobPosting)
            .WithMany()
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_CompensationPackages_JobPostingId");

        // One package per job posting
        builder.HasIndex(x => x.JobPostingId)
            .IsUnique()
            .HasDatabaseName("UQ_CompensationPackages_JobPostingId");
    }
}