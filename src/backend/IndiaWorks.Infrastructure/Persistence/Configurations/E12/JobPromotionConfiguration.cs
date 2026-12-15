using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E12;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E12;

internal sealed class JobPromotionConfiguration : IEntityTypeConfiguration<JobPromotion>
{
    public void Configure(EntityTypeBuilder<JobPromotion> builder)
    {
        builder.ToTable("JobPromotions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.PromotionProductId)
            .IsRequired();

        builder.Property(x => x.StartDate)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.EndDate)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(x => x.PromotionProduct)
            .WithMany()
            .HasForeignKey(x => x.PromotionProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.JobPosting)
            .WithMany()
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobPromotions_JobPostingId");

        builder.HasIndex(x => x.PromotionProductId)
            .HasDatabaseName("IX_JobPromotions_PromotionProductId");

        builder.HasIndex(x => x.Status)
            .HasDatabaseName("IX_JobPromotions_Status");

        builder.HasIndex(x => new { x.JobPostingId, x.Status, x.StartDate, x.EndDate })
            .HasDatabaseName("IX_JobPromotions_JobPostingId_Status_StartDate_EndDate");

        // Prevent overlapping incompatible promotions: only one Active promotion per JobPostingId
        builder.HasIndex(x => new { x.JobPostingId })
            .HasDatabaseName("UQ_JobPromotions_Active_JobPostingId")
            .HasFilter("[Status] = 'Active'")
            .IsUnique();
    }
}