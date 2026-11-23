using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E09.Create;

public sealed record NotificationMessage(
    Guid DeliveryId,
    string Channel,
    string RecipientAddress,
    string TemplateId,
    IReadOnlyDictionary<string, string> TemplateParameters,
    string? RenderedBody = null,
    string? CorrelationId = null,
    string? CallbackUrl = null);

public sealed record NotificationDispatchResult(
    bool Success,
    string? ProviderMessageId = null,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    DateTime? DispatchedAt = null)
{
    public static NotificationDispatchResult Ok(string providerMessageId, DateTime? dispatchedAt = null) =>
        new(true, providerMessageId, null, null, dispatchedAt ?? DateTime.UtcNow);

    public static NotificationDispatchResult Fail(string errorCode, string errorMessage) =>
        new(false, null, errorCode, errorMessage, null);
}

public interface INotificationProvider
{
    string ProviderName { get; }
    bool SupportsChannel(string channel);
    Task<NotificationDispatchResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken = default);
}

public interface INotificationDispatcher
{
    Task<NotificationDispatchResult> DispatchAsync(NotificationMessage message, CancellationToken cancellationToken = default);
}
