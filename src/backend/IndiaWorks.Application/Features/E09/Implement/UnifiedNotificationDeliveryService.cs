using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E09.Create;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E09.Implement;

public sealed class UnifiedNotificationDeliveryService(
    INotificationDeliveryRepository repository,
    INotificationDispatcher dispatcher,
    ILogger<UnifiedNotificationDeliveryService> logger,
    TimeProvider? timeProvider = null,
    IOperationalMetrics? metrics = null)
{
    private readonly TimeProvider _clock = timeProvider ?? TimeProvider.System;

    public async Task<NotificationDeliveryResult> DeliverAsync(
        NotificationDeliveryRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.GetUtcNow().UtcDateTime;

        // 1. Invariant & input validation
        if (request.CandidateProfileId == Guid.Empty)
        {
            return NotificationDeliveryResult.Fail("VALIDATION_FAILED", "CandidateProfileId cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(request.Channel))
        {
            return NotificationDeliveryResult.Fail("VALIDATION_FAILED", "Channel cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(request.Purpose))
        {
            return NotificationDeliveryResult.Fail("VALIDATION_FAILED", "Purpose cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(request.RecipientAddress))
        {
            return NotificationDeliveryResult.Fail("VALIDATION_FAILED", "RecipientAddress cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(request.TemplateId))
        {
            return NotificationDeliveryResult.Fail("VALIDATION_FAILED", "TemplateId cannot be empty.");
        }

        var normalizedChannel = request.Channel.Trim().ToLowerInvariant();
        var normalizedPurpose = request.Purpose.Trim();

        // 2. Candidate opt-in / preference check
        var preference = await repository.GetPreferenceAsync(
            request.CandidateProfileId,
            normalizedPurpose,
            normalizedChannel,
            cancellationToken);

        if (preference != null && !preference.IsOptIn)
        {
            logger.LogInformation(
                "Candidate {CandidateId} has opted out of notifications for purpose {Purpose} on channel {Channel}.",
                request.CandidateProfileId, normalizedPurpose, normalizedChannel);

            return NotificationDeliveryResult.Fail(
                "CHANNEL_NOT_OPTED_IN",
                $"Recipient is not opted in for notifications on channel '{normalizedChannel}' for purpose '{normalizedPurpose}'.");
        }

        if (preference == null)
        {
            preference = NotificationPreference.Create(
                request.CandidateProfileId,
                normalizedPurpose,
                normalizedChannel,
                isOptIn: true);

            await repository.AddPreferenceAsync(preference, cancellationToken);
        }

        // 3. Quiet hours policy check
        if (!request.BypassQuietHours && IsInQuietHours(now, request.QuietHoursStart, request.QuietHoursEnd, request.Timezone))
        {
            logger.LogInformation(
                "Notification for candidate {CandidateId} suppressed/queued due to active quiet hours ({Start}-{End} {Tz}).",
                request.CandidateProfileId, request.QuietHoursStart, request.QuietHoursEnd, request.Timezone);

            var queuedDelivery = NotificationDelivery.Create(
                preference.Id,
                normalizedChannel,
                "QUEUED",
                createdAt: now);

            await repository.AddDeliveryAsync(queuedDelivery, cancellationToken);

            return NotificationDeliveryResult.Queued(
                queuedDelivery.Id,
                "QUIET_HOURS_ACTIVE",
                "Notification deferred/queued due to recipient quiet hours policy.");
        }

        // 4. Template rendering
        var renderedBody = RenderTemplate(request.TemplateId, request.TemplateParameters, request.RawTemplateBody);

        // 5. Create delivery tracking record
        var delivery = NotificationDelivery.Create(
            preference.Id,
            normalizedChannel,
            "QUEUED",
            createdAt: now);

        await repository.AddDeliveryAsync(delivery, cancellationToken);

        // 6. Provider dispatch
        var message = new NotificationMessage(
            DeliveryId: delivery.Id,
            Channel: normalizedChannel,
            RecipientAddress: request.RecipientAddress.Trim(),
            TemplateId: request.TemplateId.Trim(),
            TemplateParameters: request.TemplateParameters ?? new Dictionary<string, string>(),
            RenderedBody: renderedBody,
            CorrelationId: request.CorrelationId,
            CallbackUrl: request.CallbackUrl);

        try
        {
            var dispatchResult = await dispatcher.DispatchAsync(message, cancellationToken);

            if (dispatchResult.Success)
            {
                var dispatchedAt = dispatchResult.DispatchedAt ?? now;
                delivery.MarkSent(dispatchResult.ProviderMessageId, dispatchedAt);
                await repository.UpdateDeliveryAsync(delivery, cancellationToken);

                logger.LogInformation(
                    "Notification delivery {DeliveryId} successfully sent via provider with ID {ProviderMsgId}.",
                    delivery.Id, dispatchResult.ProviderMessageId);

                return NotificationDeliveryResult.Ok(
                    delivery.Id,
                    "SENT",
                    dispatchResult.ProviderMessageId,
                    dispatchedAt);
            }

            metrics?.RecordNotificationFailure();

            var errMsg = dispatchResult.ErrorMessage ?? "Provider dispatch failed.";
            delivery.MarkFailed(errMsg);
            await repository.UpdateDeliveryAsync(delivery, cancellationToken);

            logger.LogWarning(
                "Notification delivery {DeliveryId} failed with code {ErrorCode}: {ErrorMessage}",
                delivery.Id, dispatchResult.ErrorCode, errMsg);

            return NotificationDeliveryResult.Fail(
                dispatchResult.ErrorCode ?? "PROVIDER_FAILURE",
                errMsg,
                delivery.Id);
        }
        catch (Exception ex)
        {
            metrics?.RecordNotificationFailure();
            delivery.MarkFailed(ex.Message);
            await repository.UpdateDeliveryAsync(delivery, cancellationToken);

            logger.LogError(ex, "Unexpected error dispatching notification delivery {DeliveryId}", delivery.Id);

            return NotificationDeliveryResult.Fail("PROVIDER_FAILURE", ex.Message, delivery.Id);
        }
    }

    public async Task<NotificationDeliveryResult> UpdateDeliveryStatusAsync(
        UpdateDeliveryStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        NotificationDelivery? delivery = null;

        if (request.DeliveryId.HasValue && request.DeliveryId.Value != Guid.Empty)
        {
            delivery = await repository.GetDeliveryByIdAsync(request.DeliveryId.Value, cancellationToken);
        }
        else if (!string.IsNullOrWhiteSpace(request.ProviderMessageId))
        {
            delivery = await repository.GetDeliveryByProviderMessageIdAsync(request.ProviderMessageId, cancellationToken);
        }

        if (delivery == null)
        {
            return NotificationDeliveryResult.Fail("NOT_FOUND", "Notification delivery record not found.");
        }

        var ts = request.Timestamp ?? _clock.GetUtcNow().UtcDateTime;
        var targetStatus = request.Status.Trim().ToUpperInvariant();

        switch (targetStatus)
        {
            case "DELIVERED":
                delivery.MarkDelivered(ts);
                break;
            case "OPENED":
                delivery.MarkOpened(ts);
                break;
            case "CLICKED":
                delivery.MarkClicked(ts);
                break;
            case "FAILED":
                delivery.MarkFailed(request.ErrorMessage ?? "Delivery failed reported by provider.");
                break;
            default:
                return NotificationDeliveryResult.Fail("VALIDATION_FAILED", $"Unknown or unsupported status transition: {request.Status}");
        }

        await repository.UpdateDeliveryAsync(delivery, cancellationToken);

        return NotificationDeliveryResult.Ok(
            delivery.Id,
            delivery.Status,
            delivery.ProviderMessageId,
            ts);
    }

    public async Task<IReadOnlyList<InAppNotificationDto>> GetInAppNotificationsForCandidateAsync(
        Guid candidateProfileId,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        if (candidateProfileId == Guid.Empty)
        {
            return Array.Empty<InAppNotificationDto>();
        }

        var deliveries = await repository.GetInAppDeliveriesByCandidateAsync(candidateProfileId, unreadOnly, cancellationToken);
        return deliveries.Select(d => MapToDto(d)).ToList();
    }

    public async Task<IReadOnlyList<InAppNotificationDto>> GetInAppNotificationsForOrganisationAsync(
        Guid organisationId,
        bool unreadOnly = false,
        CancellationToken cancellationToken = default)
    {
        if (organisationId == Guid.Empty)
        {
            return Array.Empty<InAppNotificationDto>();
        }

        var deliveries = await repository.GetInAppDeliveriesByOrganisationAsync(organisationId, unreadOnly, cancellationToken);
        return deliveries.Select(d => MapToDto(d)).ToList();
    }

    public async Task<bool> MarkNotificationReadAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default)
    {
        if (notificationId == Guid.Empty)
        {
            return false;
        }

        var now = _clock.GetUtcNow().UtcDateTime;
        return await repository.MarkDeliveryReadAsync(notificationId, now, cancellationToken);
    }

    private static InAppNotificationDto MapToDto(NotificationDelivery delivery)
    {
        var purpose = delivery.NotificationPreference?.Purpose ?? "Notification";
        var isRead = delivery.Status == "OPENED" || delivery.Status == "CLICKED" || delivery.OpenedAt.HasValue;
        var title = $"{purpose} Update";
        var body = $"You have a new update regarding {purpose.ToLowerInvariant()}.";

        return new InAppNotificationDto(
            Id: delivery.Id,
            NotificationPreferenceId: delivery.NotificationPreferenceId,
            Title: title,
            Body: body,
            Purpose: purpose,
            Channel: delivery.Channel,
            Status: delivery.Status,
            IsRead: isRead,
            CreatedAt: delivery.CreatedAt,
            ReadAt: delivery.OpenedAt);
    }

    private static string RenderTemplate(
        string templateId,
        IReadOnlyDictionary<string, string>? parameters,
        string? rawBody)
    {
        if (!string.IsNullOrWhiteSpace(rawBody))
        {
            var result = new StringBuilder(rawBody);
            if (parameters != null)
            {
                foreach (var (k, v) in parameters)
                {
                    result.Replace($"{{{k}}}", v);
                    result.Replace($"{{{{{k}}}}}", v);
                }
            }
            return result.ToString();
        }

        var sb = new StringBuilder();
        sb.Append($"[Template:{templateId}]");
        if (parameters != null && parameters.Count > 0)
        {
            sb.Append(' ');
            foreach (var (k, v) in parameters)
            {
                sb.Append($"{k}={v};");
            }
        }
        return sb.ToString().TrimEnd();
    }

    private static bool IsInQuietHours(
        DateTime utcNow,
        string? quietHoursStart,
        string? quietHoursEnd,
        string? timezone)
    {
        if (string.IsNullOrWhiteSpace(quietHoursStart) || string.IsNullOrWhiteSpace(quietHoursEnd))
            return false;

        if (!TryParseTimeSpan(quietHoursStart, out var start) ||
            !TryParseTimeSpan(quietHoursEnd, out var end))
            return false;

        DateTime localTime;
        try
        {
            var tz = string.IsNullOrWhiteSpace(timezone) ? "Asia/Kolkata" : timezone.Trim();
            var tzInfo = TimeZoneInfo.FindSystemTimeZoneById(tz);
            localTime = TimeZoneInfo.ConvertTimeFromUtc(utcNow, tzInfo);
        }
        catch
        {
            // Fallback for India Standard Time (+05:30)
            localTime = utcNow.AddHours(5.5);
        }

        var timeOfDay = localTime.TimeOfDay;

        if (start <= end)
        {
            return timeOfDay >= start && timeOfDay <= end;
        }

        // Overnight window (e.g., 22:00 to 07:00)
        return timeOfDay >= start || timeOfDay <= end;
    }

    private static bool TryParseTimeSpan(string value, out TimeSpan result)
    {
        var formats = new[] { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss", @"h\:mm\:ss" };
        return TimeSpan.TryParseExact(value.Trim(), formats, CultureInfo.InvariantCulture, out result);
    }
}
