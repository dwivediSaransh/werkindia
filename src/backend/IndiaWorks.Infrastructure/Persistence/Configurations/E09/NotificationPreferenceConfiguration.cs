using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E09;

public sealed class NotificationPreferenceConfiguration : IEntityTypeConfiguration<NotificationPreference>
{
    public void Configure(EntityTypeBuilder<NotificationPreference> builder)
    {
        builder.ToTable("NotificationPreference", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.Purpose)
            .IsRequired()
            .HasMaxLength(NotificationPreference.MaxPurposeLength);

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasMaxLength(NotificationPreference.MaxChannelLength)
            .IsUnicode(false);

        builder.Property(x => x.IsOptIn)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .HasPrecision(3);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.CandidateProfileId, x.Purpose, x.Channel })
            .IsUnique()
            .HasDatabaseName("UQ_NotificationPreference_Candidate_Purpose_Channel");
    }
}