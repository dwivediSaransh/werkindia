using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E09.Create;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E09;

public class CreateTests
{
    [Theory]
    [InlineData(AlertChannel.Sms, "+919876543210")]
    [InlineData(AlertChannel.WhatsApp, "+919876543210")]
    [InlineData(AlertChannel.Email, "candidate@indiaworks.local")]
    [InlineData(AlertChannel.Push, "push_device_token_xyz")]
    public async Task DevNotificationProvider_SendsAcrossAllSupportedChannels(string channel, string recipient)
    {
        var provider = new DevNotificationProvider(NullLogger<DevNotificationProvider>.Instance);

        var deliveryId = Guid.NewGuid();
        var templateParams = new Dictionary<string, string>
        {
            ["JobTitle"] = "Fitter / Welder",
            ["CompanyName"] = "Tata Motors",
            ["City"] = "Pune",
            ["JobUrl"] = "https://indiaworks.local/jobs/j123"
        };

        var message = new NotificationMessage(
            DeliveryId: deliveryId,
            Channel: channel,
            RecipientAddress: recipient,
            TemplateId: "job_alert_instant_v1",
            TemplateParameters: templateParams,
            CorrelationId: "corr-101",
            CallbackUrl: "https://api.indiaworks.local/webhooks/delivery");

        var result = await provider.SendAsync(message);

        Assert.True(result.Success);
        Assert.NotNull(result.ProviderMessageId);
        Assert.StartsWith($"dev_{channel.ToLowerInvariant()}_", result.ProviderMessageId);
        Assert.NotNull(result.DispatchedAt);

        Assert.Single(provider.SentMessages);
        var sent = provider.SentMessages[0];
        Assert.Equal(deliveryId, sent.DeliveryId);
        Assert.Equal(recipient, sent.RecipientAddress);
        Assert.Equal(channel, sent.Channel);
        Assert.Contains("Tata Motors", sent.RenderedBody);
    }

    [Fact]
    public async Task DevNotificationProvider_MissingRecipient_ReturnsFailure()
    {
        var provider = new DevNotificationProvider(NullLogger<DevNotificationProvider>.Instance);

        var message = new NotificationMessage(
            DeliveryId: Guid.NewGuid(),
            Channel: AlertChannel.Sms,
            RecipientAddress: "",
            TemplateId: "test_template",
            TemplateParameters: new Dictionary<string, string>());

        var result = await provider.SendAsync(message);

        Assert.False(result.Success);
        Assert.Equal("MISSING_RECIPIENT", result.ErrorCode);
    }

    [Fact]
    public async Task DevNotificationProvider_UnsupportedChannel_ReturnsFailure()
    {
        var provider = new DevNotificationProvider(NullLogger<DevNotificationProvider>.Instance);

        var message = new NotificationMessage(
            DeliveryId: Guid.NewGuid(),
            Channel: "PIGEON_POST",
            RecipientAddress: "coop-4",
            TemplateId: "test_template",
            TemplateParameters: new Dictionary<string, string>());

        var result = await provider.SendAsync(message);

        Assert.False(result.Success);
        Assert.Equal("UNSUPPORTED_CHANNEL", result.ErrorCode);
    }

    [Fact]
    public async Task NotificationDispatcher_DispatchesToRegisteredProvider()
    {
        var devProvider = new DevNotificationProvider(NullLogger<DevNotificationProvider>.Instance);
        var dispatcher = new NotificationDispatcher(
            new[] { devProvider },
            NullLogger<NotificationDispatcher>.Instance);

        var message = new NotificationMessage(
            DeliveryId: Guid.NewGuid(),
            Channel: AlertChannel.WhatsApp,
            RecipientAddress: "+919999999999",
            TemplateId: "test_template",
            TemplateParameters: new Dictionary<string, string> { ["Key"] = "Val" });

        var result = await dispatcher.DispatchAsync(message);

        Assert.True(result.Success);
        Assert.Single(devProvider.SentMessages);
    }

    [Fact]
    public async Task NotificationDispatcher_UnsupportedChannel_ReturnsNoProviderError()
    {
        var dispatcher = new NotificationDispatcher(
            Array.Empty<INotificationProvider>(),
            NullLogger<NotificationDispatcher>.Instance);

        var message = new NotificationMessage(
            DeliveryId: Guid.NewGuid(),
            Channel: AlertChannel.Email,
            RecipientAddress: "user@test.local",
            TemplateId: "test",
            TemplateParameters: new Dictionary<string, string>());

        var result = await dispatcher.DispatchAsync(message);

        Assert.False(result.Success);
        Assert.Equal("NO_PROVIDER", result.ErrorCode);
    }

    [Fact]
    public void NotificationContracts_ContainNoForbiddenSecretFields()
    {
        var types = new[] { typeof(NotificationMessage), typeof(NotificationDispatchResult) };
        foreach (var type in types)
        {
            var propertyNames = type.GetProperties().Select(p => p.Name.ToLowerInvariant()).ToList();
            Assert.DoesNotContain("aadhaar", propertyNames);
            Assert.DoesNotContain("pan", propertyNames);
            Assert.DoesNotContain("password", propertyNames);
        }
    }
}
