using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobEducationRequirementConfiguration : IEntityTypeConfiguration<JobEducationRequirement>
{
    public void Configure(EntityTypeBuilder<JobEducationRequirement> builder)
    {
        builder.ToTable("JobEducationRequirements");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.EducationLevelCode)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(x => x.CourseCode)
            .IsRequired(false)
            .HasMaxLength(50);

        builder.Property(x => x.Level)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ApplicationGate)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobEducationRequirements)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobEducationRequirements_JobPostingId");

        builder.HasIndex(x => x.EducationLevelCode)
            .HasDatabaseName("IX_JobEducationRequirements_EducationLevelCode");
    }
}
