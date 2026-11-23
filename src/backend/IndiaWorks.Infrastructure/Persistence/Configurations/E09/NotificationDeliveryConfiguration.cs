using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E09;

public sealed class NotificationDeliveryConfiguration : IEntityTypeConfiguration<NotificationDelivery>
{
    public void Configure(EntityTypeBuilder<NotificationDelivery> builder)
    {
        builder.ToTable("NotificationDelivery", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.NotificationPreferenceId)
            .IsRequired();

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasMaxLength(NotificationDelivery.MaxChannelLength)
            .IsUnicode(false);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(NotificationDelivery.MaxStatusLength)
            .IsUnicode(false);

        builder.Property(x => x.ProviderMessageId)
            .HasMaxLength(NotificationDelivery.MaxProviderMessageIdLength);

        builder.Property(x => x.SentAt)
            .HasPrecision(3);

        builder.Property(x => x.DeliveredAt)
            .HasPrecision(3);

        builder.Property(x => x.OpenedAt)
            .HasPrecision(3);

        builder.Property(x => x.ClickedAt)
            .HasPrecision(3);

        builder.Property(x => x.ErrorMessage)
            .HasMaxLength(NotificationDelivery.MaxErrorMessageLength);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.NotificationPreference)
            .WithMany()
            .HasForeignKey(x => x.NotificationPreferenceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.NotificationPreferenceId, x.CreatedAt })
            .HasDatabaseName("IX_NotificationDelivery_Preference_CreatedAt");

        builder.HasIndex(x => new { x.Channel, x.Status, x.CreatedAt })
            .HasDatabaseName("IX_NotificationDelivery_Channel_Status_CreatedAt");
    }
}