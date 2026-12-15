using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E12;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E12;

internal sealed class PromotionAttributionEventConfiguration : IEntityTypeConfiguration<PromotionAttributionEvent>
{
    public void Configure(EntityTypeBuilder<PromotionAttributionEvent> builder)
    {
        builder.ToTable("PromotionAttributionEvents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPromotionId)
            .IsRequired();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired(false);

        builder.Property(x => x.EventType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.OccurredAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.SessionId)
            .IsRequired(false);

        builder.HasOne(x => x.JobPromotion)
            .WithMany()
            .HasForeignKey(x => x.JobPromotionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.JobPromotionId, x.EventType, x.OccurredAt })
            .HasDatabaseName("IX_PromoAttr_Promo_Event");

        builder.HasIndex(x => x.CandidateProfileId)
            .HasDatabaseName("IX_PromotionAttributionEvents_CandidateProfileId");
    }
}
