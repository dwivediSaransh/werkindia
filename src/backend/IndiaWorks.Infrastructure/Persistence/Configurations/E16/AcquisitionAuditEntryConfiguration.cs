using IndiaWorks.Domain.E16;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E16;

internal sealed class AcquisitionAuditEntryConfiguration : IEntityTypeConfiguration<AcquisitionAuditEntry>
{
    public void Configure(EntityTypeBuilder<AcquisitionAuditEntry> builder)
    {
        builder.ToTable("AcquisitionAuditEntries", "dbo");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.EventType)
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(x => x.ActorType)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(x => x.ActorId)
            .HasMaxLength(200);
        builder.Property(x => x.Reason)
            .HasMaxLength(200);
        builder.Property(x => x.CorrelationId)
            .HasMaxLength(200);
        builder.Property(x => x.Outcome)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(x => x.ErrorCode)
            .HasMaxLength(100);
        builder.Property(x => x.OccurredAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne<AcquisitionLead>()
            .WithMany()
            .HasForeignKey(x => x.LeadId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.LeadId, x.OccurredAt })
            .HasDatabaseName("IX_AcquisitionAuditEntries_Lead_OccurredAt");
        builder.HasIndex(x => new { x.EventType, x.OccurredAt })
            .HasDatabaseName("IX_AcquisitionAuditEntries_Event_OccurredAt");
    }
}
