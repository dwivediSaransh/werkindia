using System;
using System.Collections.Generic;
using IndiaWorks.Api.GraphQL.E04.Types;

namespace IndiaWorks.Api.GraphQL.E10.Types;

public sealed record PageInfoDto(
    bool HasNextPage,
    bool HasPreviousPage,
    string? StartCursor,
    string? EndCursor
);

public sealed record MaskedCandidateCardType(
    Guid Id,
    string DisplayName,
    bool AlreadyUnlocked,
    string? ContactPhone,
    string? ContactEmail,
    string RelationshipStage,
    int NotesCount,
    IReadOnlyList<string> Tags
);

public sealed record ScreeningAnswerSummaryType(
    string RequirementKey,
    string? AnswerJson,
    string EvaluationStatus
);

public sealed record JobApplicantEdgeV7(
    string Cursor,
    Guid ApplicationId,
    DateTime AppliedAt,
    string Status,
    MaskedCandidateCardType Candidate,
    IReadOnlyList<ScreeningAnswerSummaryType> RequirementAnswers
);

public sealed record JobApplicantConnectionV7(
    IReadOnlyList<JobApplicantEdgeV7> Edges,
    PageInfoDto PageInfo,
    int TotalCount,
    CandidateAccessStatusResult AccessStatus,
    Guid OrganisationId
);
