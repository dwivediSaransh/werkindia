using HotChocolate.Types;
using IndiaWorks.Domain.E13;

namespace IndiaWorks.Api.GraphQL.E13.Types;

/// <summary>
/// GraphQL output type for a moderation decision result.
/// </summary>
public sealed class JobModerationDecisionResult
{
    [GraphQLType(typeof(NonNullType<BooleanType>))]
    public bool Success { get; set; }

    [GraphQLType(typeof(IdType))]
    public Guid? ReviewId { get; set; }

    [GraphQLType(typeof(IdType))]
    public Guid? JobPostingId { get; set; }

    [GraphQLType(typeof(NonNullType<StringType>))]
    public string? Status { get; set; }

    [GraphQLType(typeof(StringType))]
    public string? Reason { get; set; }

    [GraphQLType(typeof(StringType))]
    public string? ErrorCode { get; set; }

    [GraphQLType(typeof(StringType))]
    public string? ErrorMessage { get; set; }
}
