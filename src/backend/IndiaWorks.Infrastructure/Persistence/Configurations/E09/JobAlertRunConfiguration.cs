using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E09;

public sealed class JobAlertRunConfiguration : IEntityTypeConfiguration<JobAlertRun>
{
    public void Configure(EntityTypeBuilder<JobAlertRun> builder)
    {
        builder.ToTable("JobAlertRun", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.JobAlertSubscriptionId)
            .IsRequired();

        builder.Property(x => x.WatermarkFrom)
            .HasPrecision(3);

        builder.Property(x => x.WatermarkTo)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.MatchedCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(x => x.StartedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.CompletedAt)
            .HasPrecision(3);

        builder.Property(x => x.ErrorCode)
            .HasMaxLength(50)
            .IsUnicode(false);

        builder.HasOne(x => x.JobAlertSubscription)
            .WithMany(x => x.Runs)
            .HasForeignKey(x => x.JobAlertSubscriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.JobAlertSubscriptionId, x.StartedAt })
            .HasDatabaseName("IX_JobAlertRun_Alert_Time");
    }
}
