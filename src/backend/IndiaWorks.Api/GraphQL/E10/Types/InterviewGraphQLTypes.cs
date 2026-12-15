using System;
using HotChocolate;

namespace IndiaWorks.Api.GraphQL.E10.Types;

[GraphQLName("Interview")]
public sealed record CandidateInterviewType(
    Guid Id,
    Guid ApplicationId,
    Guid OrganisationId,
    [property: GraphQLName("interviewType")] string InterviewType,
    DateTime ScheduledStartAt,
    DateTime? ScheduledEndAt,
    string? Timezone,
    string? LocationText,
    string Status,
    string? Outcome,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public sealed record ScheduleInterviewInput(
    Guid OrganisationId,
    Guid ApplicationId,
    string InterviewType,
    DateTime StartAt,
    DateTime? EndAt = null,
    string? Timezone = null,
    string? LocationText = null,
    string? Notes = null
);

public sealed record RescheduleInterviewInput(
    Guid OrganisationId,
    Guid InterviewId,
    DateTime StartAt,
    DateTime? EndAt = null,
    string? Timezone = null,
    string? LocationText = null,
    string? Notes = null
);

public sealed record CancelInterviewInput(
    Guid OrganisationId,
    Guid InterviewId,
    string? Reason = null
);

public sealed record CompleteInterviewInput(
    Guid OrganisationId,
    Guid InterviewId,
    string? Outcome = null,
    string? Notes = null
);
