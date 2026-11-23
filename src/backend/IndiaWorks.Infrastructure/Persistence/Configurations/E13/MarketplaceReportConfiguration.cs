using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E13;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E13;

/// <summary>
/// EF mapping for <see cref="MarketplaceReport"/>.
/// Table: MarketplaceReports
/// Reporter: Restrict foreign key (preserves auditable history; reporter account may be removed).
/// Status: nvarchar(20) string-conversion mapping for the moderation enum.
/// </summary>
public sealed class MarketplaceReportConfiguration : IEntityTypeConfiguration<MarketplaceReport>
{
    public void Configure(EntityTypeBuilder<MarketplaceReport> builder)
    {
        builder.ToTable("MarketplaceReports");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.TargetType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.TargetId)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.ReasonCode)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(x => x.Details)
            .IsRequired(false)
            .HasMaxLength(2000);

        builder.Property(x => x.ReporterUserId)
            .IsRequired(false);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Resolution)
            .IsRequired(false)
            .HasMaxLength(2000);

        builder.Property(x => x.ResolutionAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasPrecision(3);

        // Reporter foreign key - Restrict preserves auditable history; no cascade
        // delete from UserAccounts.
        builder.HasOne(x => x.ReporterUserAccount)
            .WithMany()
            .HasForeignKey(x => x.ReporterUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Moderation state index.
        builder.HasIndex(x => x.Status)
            .HasDatabaseName("IX_MarketplaceReports_Status");

        // Fast lookup of all reports for a single target.
        builder.HasIndex(x => new { x.TargetType, x.TargetId })
            .HasDatabaseName("IX_MarketplaceReports_TargetType_TargetId");
    }
}
