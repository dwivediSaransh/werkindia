using System;

namespace IndiaWorks.Api.GraphQL.E09.Types;

public sealed class InAppNotificationType
{
    public Guid Id { get; set; }
    public Guid NotificationPreferenceId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}

public sealed record MarkNotificationReadInput(
    Guid NotificationId,
    Guid? CandidateProfileId = null,
    Guid? OrganisationId = null);

public sealed class MarkNotificationReadPayload
{
    public bool Success { get; set; }
    public Guid? NotificationId { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }

    public static MarkNotificationReadPayload Ok(Guid notificationId) =>
        new() { Success = true, NotificationId = notificationId };

    public static MarkNotificationReadPayload Fail(string errorCode, string errorMessage, Guid? notificationId = null) =>
        new() { Success = false, NotificationId = notificationId, ErrorCode = errorCode, ErrorMessage = errorMessage };
}
