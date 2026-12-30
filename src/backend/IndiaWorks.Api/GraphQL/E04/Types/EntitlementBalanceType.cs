using IndiaWorks.Domain.E04;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>Stored allowance and usage for an organisation's active plan version.</summary>
public sealed record EntitlementBalanceType
{
    public string EntitlementDefinitionCode { get; init; } = string.Empty;
    public EntitlementUnit Unit { get; init; }
    public ResetCadence Cadence { get; init; }
    public decimal? Allowance { get; init; }
    public decimal Consumption { get; init; }
    public decimal? Available { get; init; }

    public int Limit => LegacyCount(Allowance ?? 0);
    public int Used => LegacyCount(Consumption);
    public int Remaining => Limit - Used;

    private static int LegacyCount(decimal amount) => (int)Math.Clamp(decimal.Truncate(amount), 0, int.MaxValue);
}
