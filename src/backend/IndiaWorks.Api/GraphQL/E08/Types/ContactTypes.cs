using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Api.GraphQL.E08.Types;

public sealed class RecordCandidateContactEventInput
{
    public Guid CandidateProfileId { get; set; }
    public Guid JobPostingId { get; set; }
    public ContactChannel Channel { get; set; }
    public Guid? CandidateApplicationId { get; set; }
    public string? Outcome { get; set; }
}

public sealed class RecordCandidateContactEventPayload
{
    public bool Success { get; set; }
    public Guid? EventId { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class CheckContactAvailabilityInput
{
    public Guid CandidateProfileId { get; set; }
    public Guid JobPostingId { get; set; }
    public ContactChannel Channel { get; set; }
}

public sealed class CheckContactAvailabilityPayload
{
    public bool IsAllowed { get; set; }
    public ContactChannel RequestedChannel { get; set; }
    public IReadOnlyList<ContactChannel> AllowedChannels { get; set; } = Array.Empty<ContactChannel>();
    public bool RequiresApplication { get; set; }
    public bool HasApplication { get; set; }
    public string? WindowStartTime { get; set; }
    public string? WindowEndTime { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}
