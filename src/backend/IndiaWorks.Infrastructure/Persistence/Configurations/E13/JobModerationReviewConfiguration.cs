using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E13;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E13;

internal sealed class JobModerationReviewConfiguration : IEntityTypeConfiguration<JobModerationReview>
{
    public void Configure(EntityTypeBuilder<JobModerationReview> builder)
    {
        builder.ToTable("JobModerationReviews");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Reason)
            .IsRequired(false)
            .HasMaxLength(2000);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.JobPosting)
            .WithOne()
            .HasForeignKey<JobModerationReview>(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobModerationReviews_JobPostingId")
            .IsUnique();

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("IX_JobModerationReviews_Status");
    }
}