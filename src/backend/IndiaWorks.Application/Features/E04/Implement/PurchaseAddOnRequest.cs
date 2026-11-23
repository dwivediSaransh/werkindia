using System;

namespace IndiaWorks.Application.Features.E04.Implement;

/// <summary>
/// Request to purchase an add-on credit bundle.
/// </summary>
public sealed class PurchaseAddOnRequest
{
    /// <summary>
    /// Type of add-on credit to purchase.
    /// </summary>
    public AddOnType AddOnType { get; set; }

    /// <summary>
    /// Number of credits to purchase.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Optional organisation ID (if not provided, inferred from actor context).
    /// </summary>
    public Guid? OrganisationId { get; set; }

    /// <summary>
    /// Optional currency (defaults to system configuration).
    /// </summary>
    public string? Currency { get; set; }
}