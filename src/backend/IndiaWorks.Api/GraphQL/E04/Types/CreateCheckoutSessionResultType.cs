using System;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Result of creating a checkout session.
/// </summary>
public sealed record CreateCheckoutSessionResultType
{
    public string CheckoutUrl { get; init; } = string.Empty;
    public string SessionId { get; init; } = string.Empty;
    public string ProviderSessionId { get; init; } = string.Empty;
    public bool Success { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
}