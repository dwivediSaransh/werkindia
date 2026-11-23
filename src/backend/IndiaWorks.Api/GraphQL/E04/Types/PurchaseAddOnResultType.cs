using System;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Result of purchasing an add-on.
/// </summary>
public sealed record PurchaseAddOnResultType
{
    public bool IsSuccessful { get; init; }
    public Guid? InboxId { get; init; }
    public string? RedirectUrl { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
}