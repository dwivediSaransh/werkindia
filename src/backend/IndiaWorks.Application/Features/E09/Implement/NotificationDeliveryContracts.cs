using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Application.Features.E09.Implement;

public sealed record NotificationDeliveryRequest(
    Guid CandidateProfileId,
    string Purpose,
    string Channel,
    string RecipientAddress,
    string TemplateId,
    IReadOnlyDictionary<string, string>? TemplateParameters = null,
    string? RawTemplateBody = null,
    string? QuietHoursStart = null,
    string? QuietHoursEnd = null,
    string? Timezone = null,
    bool BypassQuietHours = false,
    string? CorrelationId = null,
    string? CallbackUrl = null);

public sealed record NotificationDeliveryResult(
    bool IsSuccess,
    Guid? DeliveryId = null,
    string? Status = null,
    string? ProviderMessageId = null,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    DateTime? DispatchedAt = null)
{
    public static NotificationDeliveryResult Ok(
        Guid deliveryId,
        string status,
        string? providerMessageId = null,
        DateTime? dispatchedAt = null) =>
        new(true, deliveryId, status, providerMessageId, null, null, dispatchedAt ?? DateTime.UtcNow);

    public static NotificationDeliveryResult Fail(
        string errorCode,
        string errorMessage,
        Guid? deliveryId = null) =>
        new(false, deliveryId, "FAILED", null, errorCode, errorMessage, null);

    public static NotificationDeliveryResult Queued(
        Guid deliveryId,
        string reasonCode,
        string reasonMessage) =>
        new(true, deliveryId, "QUEUED", null, reasonCode, reasonMessage, null);
}

public sealed record UpdateDeliveryStatusRequest(
    Guid? DeliveryId = null,
    string? ProviderMessageId = null,
    string Status = "",
    string? ErrorMessage = null,
    DateTime? Timestamp = null);

public interface INotificationDeliveryRepository
{
    Task<NotificationPreference?> GetPreferenceAsync(
        Guid candidateProfileId,
        string purpose,
        string channel,
        CancellationToken cancellationToken = default);

    Task AddPreferenceAsync(
        NotificationPreference preference,
        CancellationToken cancellationToken = default);

    Task UpdatePreferenceAsync(
        NotificationPreference preference,
        CancellationToken cancellationToken = default);

    Task<NotificationDelivery?> GetDeliveryByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<NotificationDelivery?> GetDeliveryByProviderMessageIdAsync(
        string providerMessageId,
        CancellationToken cancellationToken = default);

    Task AddDeliveryAsync(
        NotificationDelivery delivery,
        CancellationToken cancellationToken = default);

    Task UpdateDeliveryAsync(
        NotificationDelivery delivery,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationDelivery>> GetInAppDeliveriesByCandidateAsync(
        Guid candidateProfileId,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationDelivery>> GetInAppDeliveriesByOrganisationAsync(
        Guid organisationId,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default);

    Task<bool> MarkDeliveryReadAsync(
        Guid deliveryId,
        DateTime? readAt = null,
        CancellationToken cancellationToken = default);
}

public sealed record InAppNotificationDto(
    Guid Id,
    Guid NotificationPreferenceId,
    string Title,
    string Body,
    string Purpose,
    string Channel,
    string Status,
    bool IsRead,
    DateTime CreatedAt,
    DateTime? ReadAt);
