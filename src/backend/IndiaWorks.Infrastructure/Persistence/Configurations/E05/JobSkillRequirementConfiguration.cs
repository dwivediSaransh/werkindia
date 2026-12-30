using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobSkillRequirementConfiguration : IEntityTypeConfiguration<JobSkillRequirement>
{
    public void Configure(EntityTypeBuilder<JobSkillRequirement> builder)
    {
        builder.ToTable("JobSkillRequirements", table =>
            table.HasCheckConstraint("CK_JobSkillRequirements_MinMonthsExperience", "[MinMonthsExperience] >= 0"));
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.SkillId)
            .IsRequired();

        builder.Property(x => x.MinProficiency).HasMaxLength(30);

        builder.Property(x => x.Level)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ApplicationGate)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobSkillRequirements)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Skill)
            .WithMany()
            .HasForeignKey(x => x.SkillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobSkillRequirements_JobPostingId");

        builder.HasIndex(x => x.SkillId)
            .HasDatabaseName("IX_JobSkillRequirements_SkillId");
    }
}
