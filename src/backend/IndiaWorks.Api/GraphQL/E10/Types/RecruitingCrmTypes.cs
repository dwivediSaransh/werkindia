using System;
using System.Collections.Generic;

namespace IndiaWorks.Api.GraphQL.E10.Types;

public sealed record EmployerCandidateStageInput(
    Guid OrganisationId,
    Guid CandidateProfileId,
    string Stage,
    Guid? JobPostingId = null,
    Guid? OwnerUserAccountId = null,
    string? Source = null
);

public sealed record EmployerCandidateNoteType(
    Guid Id,
    Guid RelationshipId,
    string Note,
    Guid AuthorUserAccountId,
    DateTime CreatedAt
);

public sealed record EmployerCandidateTagType(
    Guid Id,
    Guid OrganisationId,
    string Name,
    DateTime CreatedAt
);

public sealed record EmployerCandidateRelationshipType(
    Guid Id,
    Guid OrganisationId,
    Guid CandidateProfileId,
    string Stage,
    string? Source,
    Guid? OwnerUserAccountId,
    DateTime FirstInteractionAt,
    DateTime LastInteractionAt,
    bool DoNotContact,
    IReadOnlyList<EmployerCandidateNoteType> Notes,
    IReadOnlyList<EmployerCandidateTagType> Tags,
    IReadOnlyList<Guid> LinkedJobIds
);
