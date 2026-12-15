using System;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Enum representing the subscription status.
/// </summary>
public enum SubscriptionStatusType
{
    Trialing = 0,
    Active = 1,
    Suspended = 2,
    PastDue = 3,
    Canceled = 4,
    Incomplete = 5,
    IncompleteExpired = 6
}