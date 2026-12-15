using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E09;

public sealed class JobAlertSubscriptionConfiguration : IEntityTypeConfiguration<JobAlertSubscription>
{
    public void Configure(EntityTypeBuilder<JobAlertSubscription> builder)
    {
        builder.ToTable("JobAlertSubscription", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.SavedJobSearchId);

        builder.Property(x => x.Name)
            .HasMaxLength(150);

        builder.Property(x => x.FilterJson)
            .IsRequired();

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(x => x.Frequency)
            .IsRequired()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.Timezone)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("Asia/Kolkata");

        builder.Property(x => x.QuietHoursStart)
            .HasMaxLength(10)
            .IsUnicode(false);

        builder.Property(x => x.QuietHoursEnd)
            .HasMaxLength(10)
            .IsUnicode(false);

        builder.Property(x => x.Watermark)
            .HasPrecision(3);

        builder.Property(x => x.LastDeliveredAt)
            .HasPrecision(3);

        builder.Property(x => x.ConsecutiveFailureCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.SavedJobSearch)
            .WithMany()
            .HasForeignKey(x => x.SavedJobSearchId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.IsActive, x.Channel, x.CandidateProfileId })
            .HasDatabaseName("IX_JobAlert_ActiveChannel");

        builder.HasIndex(x => x.CandidateProfileId)
            .HasDatabaseName("IX_JobAlert_CandidateProfileId");
    }
}
