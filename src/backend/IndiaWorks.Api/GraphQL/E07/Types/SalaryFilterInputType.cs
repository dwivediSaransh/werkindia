using System;

namespace IndiaWorks.Api.GraphQL.E07.Types;

/// <summary>
/// Input type for salary filter.
/// </summary>
public sealed record SalaryFilterInputType
{
    public decimal? MonthlyMin { get; init; }
    public decimal? MonthlyMax { get; init; }
    public decimal? MinimumMonthlyEquivalent { get; init; }
    public bool? IncludeIncentive { get; init; }
    public bool? BonusOffered { get; init; }
    public IReadOnlyList<string>? PayFrequencies { get; init; }
}