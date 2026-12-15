using IndiaWorks.Domain.E15;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E15;

public sealed class QueryPlanReviewLogConfiguration : IEntityTypeConfiguration<QueryPlanReviewLog>
{
    public void Configure(EntityTypeBuilder<QueryPlanReviewLog> builder)
    {
        builder.ToTable("QueryPlanReviewLogs", "analytics");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.QueryKey)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(x => x.Category)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.TargetTable)
            .IsRequired()
            .HasMaxLength(128);

        builder.Property(x => x.EstimatedCost)
            .HasPrecision(18, 4);

        builder.Property(x => x.IndexRecommendation)
            .IsRequired()
            .HasMaxLength(512);

        builder.Property(x => x.ReviewedAt)
            .IsRequired();

        builder.HasIndex(x => new { x.Category, x.ReviewedAt });
        builder.HasIndex(x => x.QueryKey);
    }
}
