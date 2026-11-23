using HotChocolate.Types;

namespace IndiaWorks.Api.GraphQL.E13.Types;

public sealed class ReportResult
{
    [GraphQLType(typeof(NonNullType<IdType>))]
    public string Id { get; set; } = string.Empty;

    [GraphQLType(typeof(NonNullType<StringType>))]
    public string Status { get; set; } = string.Empty;
}
