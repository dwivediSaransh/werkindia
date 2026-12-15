using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobPublicationEventConfiguration : IEntityTypeConfiguration<JobPublicationEvent>
{
    public void Configure(EntityTypeBuilder<JobPublicationEvent> builder)
    {
        builder.ToTable("JobPublicationEvents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.EventType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.OccurredOn)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne<JobPosting>()
            .WithMany(p => p.JobPublicationEvents)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobPublicationEvents_JobPostingId");

        builder.HasIndex(x => x.EventType)
            .HasDatabaseName("IX_JobPublicationEvents_EventType");

        builder.HasIndex(x => x.OccurredOn)
            .HasDatabaseName("IX_JobPublicationEvents_OccurredOn");
    }
}
