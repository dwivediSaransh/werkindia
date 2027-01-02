using IndiaWorks.Domain.E16;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E16;

internal sealed class AcquisitionReceiptConfiguration : IEntityTypeConfiguration<AcquisitionReceipt>
{
    public void Configure(EntityTypeBuilder<AcquisitionReceipt> builder)
    {
        builder.ToTable("AcquisitionReceipts", "dbo");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.SourceAccountId)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(x => x.SourceEventId)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(x => x.Outcome)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(x => x.PayloadHash)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(x => x.CorrelationId)
            .HasMaxLength(200);
        builder.Property(x => x.ReceivedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne<AcquisitionLead>()
            .WithMany()
            .HasForeignKey(x => x.LeadId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.SourceAccountId, x.SourceEventId })
            .IsUnique()
            .HasDatabaseName("UX_AcquisitionReceipts_SourceAccount_Event");
        builder.HasIndex(x => new { x.LeadId, x.ReceivedAt })
            .HasDatabaseName("IX_AcquisitionReceipts_Lead_ReceivedAt");
        builder.HasIndex(x => x.ReceivedAt)
            .HasDatabaseName("IX_AcquisitionReceipts_ReceivedAt");

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "CK_AcquisitionReceipts_Outcome",
                "[Outcome] IN ('Processed','Duplicate','NeedsReview','Rejected')");
        });
    }
}
