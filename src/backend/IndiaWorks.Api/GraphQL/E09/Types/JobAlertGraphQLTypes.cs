using System;
using System.Collections.Generic;

namespace IndiaWorks.Api.GraphQL.E09.Types;

public sealed class SavedJobSearchType
{
    public Guid Id { get; set; }
    public Guid CandidateProfileId { get; set; }
    public string? Name { get; set; }
    public string FilterJson { get; set; } = null!;
    public string? SortCode { get; set; }
    public bool IsDefault { get; set; }
    public short FilterSchemaVersion { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class SaveJobSearchInput
{
    public Guid CandidateProfileId { get; set; }
    public string? Name { get; set; }
    public string FilterJson { get; set; } = null!;
    public string? SortCode { get; set; } = "RELEVANCE";
    public bool MakeDefault { get; set; } = false;
    public Guid? Id { get; set; }
}

public sealed class SaveJobSearchPayload
{
    public bool Success { get; set; }
    public SavedJobSearchType? SavedSearch { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class JobAlertType
{
    public Guid Id { get; set; }
    public Guid CandidateProfileId { get; set; }
    public Guid? SavedJobSearchId { get; set; }
    public string? Name { get; set; }
    public string FilterJson { get; set; } = null!;
    public string Channel { get; set; } = null!;
    public string Frequency { get; set; } = null!;
    public bool Active { get; set; }
    public string Timezone { get; set; } = null!;
    public string? QuietHoursStart { get; set; }
    public string? QuietHoursEnd { get; set; }
    public DateTime? LastEvaluatedAt { get; set; }
    public DateTime? LastDeliveredAt { get; set; }
    public int ConsecutiveFailureCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class CreateJobAlertV2Input
{
    public Guid CandidateProfileId { get; set; }
    public Guid? SavedSearchId { get; set; }
    public string? Name { get; set; }
    public string? FilterJson { get; set; }
    public string Channel { get; set; } = null!;
    public string Frequency { get; set; } = null!;
    public string? Timezone { get; set; } = "Asia/Kolkata";
    public string? QuietHoursStart { get; set; }
    public string? QuietHoursEnd { get; set; }
    public bool ExplicitChannelOptIn { get; set; } = false;
}

public sealed class JobAlertPayload
{
    public bool Success { get; set; }
    public JobAlertType? Alert { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class JobAlertDeliveryItemType
{
    public Guid Id { get; set; }
    public Guid JobAlertRunId { get; set; }
    public Guid JobAlertSubscriptionId { get; set; }
    public Guid CandidateProfileId { get; set; }
    public Guid JobPostingId { get; set; }
    public string Channel { get; set; } = null!;
    public string DeliveryWindowKey { get; set; } = null!;
    public string? ProviderMessageId { get; set; }
    public string Status { get; set; } = null!;
    public DateTime QueuedAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class JobAlertDeliveriesConnection
{
    public IReadOnlyList<JobAlertDeliveryItemType> Items { get; set; } = Array.Empty<JobAlertDeliveryItemType>();
    public int TotalCount { get; set; }
    public string? NextCursor { get; set; }
    public bool HasNextPage => !string.IsNullOrEmpty(NextCursor);
}
