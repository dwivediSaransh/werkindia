using System;
using IndiaWorks.Application.Features.E04.Implement;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Input type for purchasing an add-on.
/// </summary>
public sealed record PurchaseAddOnInputType
{
    public AddOnType AddOnType { get; init; }
    public int Quantity { get; init; }
    public Guid OrganisationId { get; init; }
    public string? Currency { get; init; }
}