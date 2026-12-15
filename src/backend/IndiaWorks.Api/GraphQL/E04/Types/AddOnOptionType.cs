using System;
using IndiaWorks.Application.Features.E04.Implement;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Represents an available add-on option for purchase.
/// </summary>
public sealed record AddOnOptionType
{
    public AddOnType Type { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
}