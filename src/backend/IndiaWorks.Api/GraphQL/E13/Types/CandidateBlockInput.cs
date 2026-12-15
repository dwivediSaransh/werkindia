using HotChocolate.Types;

namespace IndiaWorks.Api.GraphQL.E13.Types;

/// <summary>
/// GraphQL input for the blockCandidate operation (IW8-247).
/// Target: a candidate profile within an organisation. The organisation is the
/// enforcement boundary; the caller must be an authorised, trust-role member
/// of that organisation (see OrganisationCandidateBlockEnforcementService).
/// </summary>
public sealed class CandidateBlockInput
{
    [GraphQLType(typeof(NonNullType<IdType>))]
    public Guid OrganisationId { get; set; }

    [GraphQLType(typeof(NonNullType<IdType>))]
    public Guid CandidateProfileId { get; set; }

    [GraphQLType(typeof(IdType))]
    public Guid? CallerUserAccountId { get; set; }

    [GraphQLType(typeof(NonNullType<StringType>))]
    public string Action { get; set; } = string.Empty;

    public string? Reason { get; set; }
}
