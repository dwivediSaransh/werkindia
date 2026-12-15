using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E09;

public sealed class JobAlertDeliveryConfiguration : IEntityTypeConfiguration<JobAlertDelivery>
{
    public void Configure(EntityTypeBuilder<JobAlertDelivery> builder)
    {
        builder.ToTable("JobAlertDelivery", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.JobAlertRunId)
            .IsRequired();

        builder.Property(x => x.JobAlertSubscriptionId)
            .IsRequired();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(x => x.DeliveryWindowKey)
            .IsRequired()
            .HasMaxLength(100)
            .IsUnicode(false);

        builder.Property(x => x.ProviderMessageId)
            .HasMaxLength(150);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(x => x.QueuedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.SentAt)
            .HasPrecision(3);

        builder.Property(x => x.DeliveredAt)
            .HasPrecision(3);

        builder.Property(x => x.OpenedAt)
            .HasPrecision(3);

        builder.Property(x => x.ClickedAt)
            .HasPrecision(3);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(500);

        builder.HasOne(x => x.JobAlertRun)
            .WithMany(x => x.Deliveries)
            .HasForeignKey(x => x.JobAlertRunId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.JobAlertSubscription)
            .WithMany(x => x.Deliveries)
            .HasForeignKey(x => x.JobAlertSubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.JobPosting)
            .WithMany()
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.JobAlertSubscriptionId, x.JobPostingId, x.Channel, x.DeliveryWindowKey })
            .IsUnique()
            .HasDatabaseName("UQ_JobAlertDelivery_Dedupe");

        builder.HasIndex(x => new { x.CandidateProfileId, x.QueuedAt })
            .HasDatabaseName("IX_JobAlertDelivery_Candidate_Time");
    }
}
