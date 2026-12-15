using System;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Type representing the organisation's usage of free candidate unlocks.
/// </summary>
public sealed record OrganisationUsageType
{
    public int FreeCandidateUnlockLimit { get; init; }
    public int FreeCandidateUnlockUsed { get; init; }
    public int FreeCandidateUnlockRemaining { get; init; }
}