using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobBenefitConfiguration : IEntityTypeConfiguration<JobBenefit>
{
    public void Configure(EntityTypeBuilder<JobBenefit> builder)
    {
        builder.ToTable("JobBenefits");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.BenefitTypeId)
            .IsRequired();

        builder.Property(x => x.Details)
            .IsRequired(false)
            .HasMaxLength(1000);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobBenefits)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.BenefitType)
            .WithMany()
            .HasForeignKey(x => x.BenefitTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobBenefits_JobPostingId");

        builder.HasIndex(x => x.BenefitTypeId)
            .HasDatabaseName("IX_JobBenefits_BenefitTypeId");
    }
}
