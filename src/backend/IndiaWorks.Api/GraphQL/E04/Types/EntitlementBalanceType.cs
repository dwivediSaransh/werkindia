using System;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Represents the balance of an entitlement for an organisation.
/// </summary>
public sealed record EntitlementBalanceType
{
    public string EntitlementDefinitionCode { get; init; } = string.Empty;
    public int Limit { get; init; }
    public int Used { get; init; }
    public int Remaining => Limit - Used;
}