using HotChocolate.Types;

namespace IndiaWorks.Api.GraphQL.E13.Types;

/// <summary>
/// GraphQL input for applying a moderation decision (Approve/Reject/Suspend).
/// </summary>
public sealed class JobModerationDecisionInput
{
    [GraphQLType(typeof(NonNullType<IdType>))]
    public Guid JobPostingId { get; set; }

    [GraphQLType(typeof(NonNullType<StringType>))]
    public string Decision { get; set; } = string.Empty;

    [GraphQLType(typeof(StringType))]
    public string? Reason { get; set; }

    [GraphQLType(typeof(IdType))]
    public Guid? CallerUserAccountId { get; set; }

    [GraphQLType(typeof(IdType))]
    public Guid? OrganisationId { get; set; }

    [GraphQLType(typeof(StringType))]
    public string? CorrelationId { get; set; }
}
