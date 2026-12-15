using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobScheduleConfiguration : IEntityTypeConfiguration<JobSchedule>
{
    public void Configure(EntityTypeBuilder<JobSchedule> builder)
    {
        builder.ToTable("JobSchedules");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.ShiftStartTime)
            .IsRequired(false)
            .HasPrecision(0);

        builder.Property(x => x.ShiftEndTime)
            .IsRequired(false)
            .HasPrecision(0);

        builder.Property(x => x.Monday).IsRequired();
        builder.Property(x => x.Tuesday).IsRequired();
        builder.Property(x => x.Wednesday).IsRequired();
        builder.Property(x => x.Thursday).IsRequired();
        builder.Property(x => x.Friday).IsRequired();
        builder.Property(x => x.Saturday).IsRequired();
        builder.Property(x => x.Sunday).IsRequired();

        builder.Property(x => x.IsNightShift).IsRequired();
        builder.Property(x => x.IsRotational).IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobSchedules)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobSchedules_JobPostingId");
    }
}
