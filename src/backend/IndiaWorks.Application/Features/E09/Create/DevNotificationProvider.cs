using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E09.Create;

public sealed class DevNotificationProvider(ILogger<DevNotificationProvider> logger) : INotificationProvider
{
    private readonly ConcurrentBag<NotificationMessage> _sentMessages = new();

    public string ProviderName => "DevNotificationProvider";

    public IReadOnlyList<NotificationMessage> SentMessages => _sentMessages.ToList();

    public bool SupportsChannel(string channel) =>
        AlertChannel.IsValid(channel);

    public Task<NotificationDispatchResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message.RecipientAddress))
        {
            logger.LogWarning("DevNotificationProvider send rejected: missing recipient address for delivery {DeliveryId}", message.DeliveryId);
            return Task.FromResult(NotificationDispatchResult.Fail("MISSING_RECIPIENT", "Recipient address is required."));
        }

        if (!SupportsChannel(message.Channel))
        {
            logger.LogWarning("DevNotificationProvider send rejected: unsupported channel {Channel}", message.Channel);
            return Task.FromResult(NotificationDispatchResult.Fail("UNSUPPORTED_CHANNEL", $"Channel {message.Channel} is not supported."));
        }

        var renderedBody = RenderTemplate(message);
        var messageWithBody = message with { RenderedBody = renderedBody };

        _sentMessages.Add(messageWithBody);

        var providerMessageId = $"dev_{message.Channel.ToLowerInvariant()}_{Guid.NewGuid():N}";
        logger.LogInformation(
            "DevNotificationProvider delivered message on {Channel} to {Recipient} with ID {MessageId} (Delivery={DeliveryId})",
            message.Channel,
            message.RecipientAddress,
            providerMessageId,
            message.DeliveryId);

        return Task.FromResult(NotificationDispatchResult.Ok(providerMessageId));
    }

    private static string RenderTemplate(NotificationMessage message)
    {
        if (!string.IsNullOrWhiteSpace(message.RenderedBody))
            return message.RenderedBody;

        var sb = new StringBuilder();
        sb.Append($"[Template: {message.TemplateId}] ");
        foreach (var (k, v) in message.TemplateParameters)
        {
            sb.Append($"{k}={v}; ");
        }
        return sb.ToString().TrimEnd();
    }
}

public sealed class NotificationDispatcher(
    IEnumerable<INotificationProvider> providers,
    ILogger<NotificationDispatcher> logger) : INotificationDispatcher
{
    public async Task<NotificationDispatchResult> DispatchAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        var provider = providers.FirstOrDefault(p => p.SupportsChannel(message.Channel));
        if (provider is null)
        {
            logger.LogError("No notification provider registered for channel {Channel}", message.Channel);
            return NotificationDispatchResult.Fail("NO_PROVIDER", $"No registered provider supports channel {message.Channel}");
        }

        try
        {
            return await provider.SendAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Notification dispatch failed on provider {ProviderName} for channel {Channel}",
                provider.ProviderName, message.Channel);
            return NotificationDispatchResult.Fail("PROVIDER_FAILURE", ex.Message);
        }
    }
}
