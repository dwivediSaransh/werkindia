using HotChocolate.Types;

namespace IndiaWorks.Api.GraphQL.E13.Types;

public sealed class ReportJobInput
{
    [GraphQLType(typeof(NonNullType<IdType>))]
    public string JobPostingId { get; set; } = string.Empty;

    [GraphQLType(typeof(NonNullType<StringType>))]
    public string ReasonCode { get; set; } = string.Empty;

    public string? Details { get; set; }
}
