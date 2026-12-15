using HotChocolate.Types;

namespace IndiaWorks.Api.GraphQL.E13.Types;

public sealed class ReportMarketplaceInput
{
    [GraphQLType(typeof(NonNullType<StringType>))]
    public string TargetType { get; set; } = string.Empty;

    [GraphQLType(typeof(NonNullType<IdType>))]
    public string TargetId { get; set; } = string.Empty;

    [GraphQLType(typeof(NonNullType<StringType>))]
    public string ReasonCode { get; set; } = string.Empty;

    public string? Details { get; set; }
}
