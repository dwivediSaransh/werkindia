using System;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Application.Features.E08.Implement;

public sealed record RecordContactEventRequest(
    Guid CandidateProfileId,
    Guid JobPostingId,
    ContactChannel Channel,
    Guid? CandidateApplicationId = null,
    string? Outcome = null);

public sealed record RecordContactEventResult(
    bool Success,
    Guid? EventId,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static RecordContactEventResult Ok(Guid eventId) => new(true, eventId);
    public static RecordContactEventResult Fail(string errorCode, string errorMessage) => new(false, null, errorCode, errorMessage);
}
