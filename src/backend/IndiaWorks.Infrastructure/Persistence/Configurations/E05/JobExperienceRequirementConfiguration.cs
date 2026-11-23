using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobExperienceRequirementConfiguration : IEntityTypeConfiguration<JobExperienceRequirement>
{
    public void Configure(EntityTypeBuilder<JobExperienceRequirement> builder)
    {
        builder.ToTable("JobExperienceRequirements");
        builder.HasKey(x => x.JobPostingId);

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.Policy)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(x => x.MinMonths)
            .IsRequired(false);

        builder.Property(x => x.MaxMonths)
            .IsRequired(false);

        builder.Property(x => x.Level)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ApplicationGate)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobExperienceRequirements)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobExperienceRequirements_JobPostingId");
    }
}
