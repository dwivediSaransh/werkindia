using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E06;

internal sealed class CandidateSkillConfiguration : IEntityTypeConfiguration<CandidateSkill>
{
    public void Configure(EntityTypeBuilder<CandidateSkill> builder)
    {
        builder.ToTable("CandidateSkills");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.SkillId)
            .IsRequired();

        builder.Property(x => x.Proficiency)
            .IsRequired(false)
            .HasMaxLength(30);

        builder.Property(x => x.ExperienceMonths)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(x => x.LastUsedDate)
            .IsRequired(false);

        builder.Property(x => x.VerificationStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Skill)
            .WithMany()
            .HasForeignKey(x => x.SkillId)
            .OnDelete(DeleteBehavior.Restrict);

        // A candidate records a given taxonomy skill at most once.
        builder.HasIndex(x => new { x.CandidateProfileId, x.SkillId })
            .IsUnique()
            .HasDatabaseName("UX_CandidateSkills_Profile_Skill");

        builder.HasIndex(x => x.SkillId)
            .HasDatabaseName("IX_CandidateSkills_SkillId");

        builder.HasIndex(x => x.Proficiency)
            .HasDatabaseName("IX_CandidateSkills_Proficiency");
    }
}
