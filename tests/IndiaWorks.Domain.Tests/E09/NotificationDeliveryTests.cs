using System;
using IndiaWorks.Domain.E09;
using Xunit;

namespace IndiaWorks.Domain.Tests.E09
{
    public class NotificationDeliveryTests
    {
        [Fact]
        public void Create_ValidParameters_ReturnsNotificationDelivery()
        {
            // Arrange
            var notificationPreferenceId = Guid.NewGuid();
            var channel = "email";
            var status = "SENT";

            // Act
            var delivery = NotificationDelivery.Create(notificationPreferenceId, channel, status);

            // Assert
            Assert.NotNull(delivery);
            Assert.Equal(notificationPreferenceId, delivery.NotificationPreferenceId);
            Assert.Equal(channel.ToLowerInvariant(), delivery.Channel);
            Assert.Equal(status, delivery.Status);
            Assert.Null(delivery.ProviderMessageId);
            Assert.Null(delivery.SentAt);
            Assert.Null(delivery.DeliveredAt);
            Assert.Null(delivery.OpenedAt);
            Assert.Null(delivery.ClickedAt);
            Assert.Null(delivery.ErrorMessage);
            Assert.NotEqual(Guid.Empty, delivery.Id);
            Assert.InRange(delivery.CreatedAt, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
        }

        [Fact]
        public void Create_EmptyChannel_ThrowsArgumentException()
        {
            // Arrange
            var notificationPreferenceId = Guid.NewGuid();
            var channel = "";
            var status = "SENT";

            // Act & Assert
            var exception = Assert.Throws<ArgumentException>(() =>
                NotificationDelivery.Create(notificationPreferenceId, channel, status));
            Assert.Equal("Channel must not be empty. (Parameter 'channel')", exception.Message);
        }

        [Fact]
        public void Create_EmptyStatus_ThrowsArgumentException()
        {
            // Arrange
            var notificationPreferenceId = Guid.NewGuid();

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                NotificationDelivery.Create(notificationPreferenceId, "email", ""));
        }

        [Fact]
        public void Create_EmptyNotificationPreferenceId_ThrowsArgumentException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                NotificationDelivery.Create(Guid.Empty, "email", "SENT"));
        }

        [Fact]
        public void MarkSent_SetsStatusAndSentAt()
        {
            // Arrange
            var delivery = NotificationDelivery.Create(Guid.NewGuid(), "email", "QUEUED");

            // Act
            delivery.MarkSent("provider-123");

            // Assert
            Assert.Equal("SENT", delivery.Status);
            Assert.Equal("provider-123", delivery.ProviderMessageId);
            Assert.NotNull(delivery.SentAt);
            Assert.InRange(delivery.SentAt.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
            Assert.Null(delivery.ErrorMessage);
        }

        [Fact]
        public void MarkDelivered_SetsStatusAndDeliveredAt()
        {
            // Arrange
            var delivery = NotificationDelivery.Create(Guid.NewGuid(), "sms", "SENT");

            // Act
            delivery.MarkDelivered();

            // Assert
            Assert.Equal("DELIVERED", delivery.Status);
            Assert.NotNull(delivery.DeliveredAt);
            Assert.InRange(delivery.DeliveredAt.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
            Assert.Null(delivery.ErrorMessage);
        }

        [Fact]
        public void MarkFailed_SetsStatusAndErrorMessage()
        {
            // Arrange
            var delivery = NotificationDelivery.Create(Guid.NewGuid(), "email", "QUEUED");

            // Act
            delivery.MarkFailed("Something went wrong");

            // Assert
            Assert.Equal("FAILED", delivery.Status);
            Assert.Equal("Something went wrong", delivery.ErrorMessage);
            Assert.Null(delivery.SentAt);
            Assert.Null(delivery.DeliveredAt);
            Assert.Null(delivery.OpenedAt);
            Assert.Null(delivery.ClickedAt);
        }

        [Fact]
        public void MarkOpened_SetsStatusAndOpenedAt()
        {
            // Arrange
            var delivery = NotificationDelivery.Create(Guid.NewGuid(), "email", "DELIVERED");

            // Act
            delivery.MarkOpened();

            // Assert
            Assert.Equal("OPENED", delivery.Status);
            Assert.NotNull(delivery.OpenedAt);
            Assert.InRange(delivery.OpenedAt.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
            Assert.Null(delivery.ErrorMessage);
        }

        [Fact]
        public void MarkClicked_SetsStatusAndClickedAt()
        {
            // Arrange
            var delivery = NotificationDelivery.Create(Guid.NewGuid(), "email", "OPENED");

            // Act
            delivery.MarkClicked();

            // Assert
            Assert.Equal("CLICKED", delivery.Status);
            Assert.NotNull(delivery.ClickedAt);
            Assert.InRange(delivery.ClickedAt.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
            Assert.Null(delivery.ErrorMessage);
        }
    }
}