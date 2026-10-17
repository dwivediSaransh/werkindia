using HotChocolate.Types;

namespace IndiaWorks.Api.GraphQL.E11.Types;

public sealed class RevealCandidateContactInput
{
    [GraphQLType(typeof(NonNullType<IdType>))]
    public Guid OrganisationId { get; set; }

    [GraphQLType(typeof(NonNullType<IdType>))]
    public Guid CandidateProfileId { get; set; }

    [GraphQLType(typeof(IdType))]
    public Guid? JobPostingId { get; set; }

    public string? IdempotencyKey { get; set; }

    public Guid? CallerUserAccountId { get; set; }
}