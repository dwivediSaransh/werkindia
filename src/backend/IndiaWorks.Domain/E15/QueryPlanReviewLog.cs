using System;

namespace IndiaWorks.Domain.E15;

public sealed class QueryPlanReviewLog
{
    public Guid Id { get; private set; }
    public string QueryKey { get; private set; } = default!;
    public string Category { get; private set; } = default!;
    public string TargetTable { get; private set; } = default!;
    public decimal EstimatedCost { get; private set; }
    public string IndexRecommendation { get; private set; } = default!;
    public bool IndexApplied { get; private set; }
    public DateTime ReviewedAt { get; private set; }

    private QueryPlanReviewLog() { }

    public static QueryPlanReviewLog Create(
        string queryKey,
        string category,
        string targetTable,
        decimal estimatedCost,
        string indexRecommendation,
        bool indexApplied = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(targetTable);

        return new QueryPlanReviewLog
        {
            Id = Guid.NewGuid(),
            QueryKey = queryKey.Trim(),
            Category = category.Trim(),
            TargetTable = targetTable.Trim(),
            EstimatedCost = estimatedCost,
            IndexRecommendation = indexRecommendation?.Trim() ?? string.Empty,
            IndexApplied = indexApplied,
            ReviewedAt = DateTime.UtcNow
        };
    }
}
