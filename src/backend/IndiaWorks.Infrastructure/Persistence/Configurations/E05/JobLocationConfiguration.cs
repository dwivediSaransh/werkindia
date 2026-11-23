using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobLocationConfiguration : IEntityTypeConfiguration<JobLocation>
{
    public void Configure(EntityTypeBuilder<JobLocation> builder)
    {
        builder.ToTable("JobLocation");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.GeographyId)
            .IsRequired(false);

        builder.Property(x => x.AddressLine1)
            .HasMaxLength(250)
            .IsRequired(false);

        builder.Property(x => x.AddressLine2)
            .HasMaxLength(250)
            .IsRequired(false);

        builder.Property(x => x.PostalCode)
            .HasMaxLength(12)
            .IsRequired(false);

        builder.Property(x => x.Latitude)
            .HasPrecision(9, 6)
            .IsRequired(false);

        builder.Property(x => x.Longitude)
            .HasPrecision(9, 6)
            .IsRequired(false);

        builder.Property(x => x.CandidateRadiusKm)
            .HasPrecision(8, 2)
            .IsRequired(false);

        builder.Property(x => x.IsPrimary)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobLocations)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Geography)
            .WithMany()
            .HasForeignKey(x => x.GeographyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobLocations_JobPostingId");

        builder.HasIndex(x => x.GeographyId)
            .HasDatabaseName("IX_JobLocations_GeographyId");

        builder.HasIndex(x => new { x.JobPostingId, x.IsPrimary })
            .HasDatabaseName("IX_JobLocations_JobPostingId_IsPrimary");
    }
}
