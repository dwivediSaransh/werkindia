using System;
using IndiaWorks.Domain.E09;
using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E09
{
    public class NotificationPreferenceTests
    {
        [Fact]
        public void Create_ValidParameters_ReturnsNotificationPreference()
        {
            // Arrange
            var candidateProfileId = Guid.NewGuid();
            var purpose = "job alert";
            var channel = "email";
            var isOptIn = true;

            // Act
            var preference = NotificationPreference.Create(candidateProfileId, purpose, channel, isOptIn);

            // Assert
            Assert.NotNull(preference);
            Assert.Equal(candidateProfileId, preference.CandidateProfileId);
            Assert.Equal(purpose, preference.Purpose);
            Assert.Equal(channel.ToLowerInvariant(), preference.Channel);
            Assert.Equal(isOptIn, preference.IsOptIn);
            Assert.NotEqual(Guid.Empty, preference.Id);
            Assert.InRange(preference.CreatedAt, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
            Assert.Null(preference.UpdatedAt);
        }

        [Fact]
        public void Create_EmptyPurpose_ThrowsArgumentException()
        {
            // Arrange
            var candidateProfileId = Guid.NewGuid();
            var purpose = "";
            var channel = "email";
            var isOptIn = true;

            // Act & Assert
            var exception = Assert.Throws<ArgumentException>(() =>
                NotificationPreference.Create(candidateProfileId, purpose, channel, isOptIn));
            Assert.Equal("Purpose must not be empty. (Parameter 'purpose')", exception.Message);
        }

        [Fact]
        public void Create_PurposeTooLong_ThrowsArgumentOutOfRangeException()
        {
            // Arrange
            var candidateProfileId = Guid.NewGuid();
            var purpose = new string('a', NotificationPreference.MaxPurposeLength + 1);
            var channel = "email";
            var isOptIn = true;

            // Act & Assert
            var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
                NotificationPreference.Create(candidateProfileId, purpose, channel, isOptIn));
            Assert.Contains($"Purpose must be at most {NotificationPreference.MaxPurposeLength} characters.", exception.Message);
        }

        [Fact]
        public void UpdateOptIn_ChangesOptInAndUpdatesTimestamp()
        {
            // Arrange
            var preference = NotificationPreference.Create(Guid.NewGuid(), "test", "email", false);
            var originalUpdatedAt = preference.UpdatedAt;

            // Act
            preference.UpdateOptIn(true);

            // Assert
            Assert.True(preference.IsOptIn);
            Assert.NotNull(preference.UpdatedAt);
            Assert.NotEqual(originalUpdatedAt, preference.UpdatedAt);
            Assert.InRange(preference.UpdatedAt.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
        }
    }
}