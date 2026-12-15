using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E06;

internal sealed class CandidateEducationConfiguration : IEntityTypeConfiguration<CandidateEducation>
{
    public void Configure(EntityTypeBuilder<CandidateEducation> builder)
    {
        builder.ToTable("CandidateEducations");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.EducationLevelCode)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(x => x.CourseCode)
            .IsRequired(false)
            .HasMaxLength(60);

        builder.Property(x => x.FieldOfStudy)
            .IsRequired(false)
            .HasMaxLength(150);

        builder.Property(x => x.Institution)
            .IsRequired(false)
            .HasMaxLength(250);

        builder.Property(x => x.CompletionYear)
            .IsRequired(false);

        builder.Property(x => x.IsHighest)
            .IsRequired()
            .HasDefaultValue(false);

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

        // At most one highest education record per candidate profile.
        builder.HasIndex(x => x.CandidateProfileId)
            .IsUnique()
            .HasFilter("[IsHighest] = 1")
            .HasDatabaseName("UX_CandidateEducations_Profile_Highest");

        builder.HasIndex(x => new { x.CandidateProfileId, x.EducationLevelCode })
            .HasDatabaseName("IX_CandidateEducations_Profile_Level");

        builder.HasIndex(x => x.VerificationStatus)
            .HasDatabaseName("IX_CandidateEducations_VerificationStatus");
    }
}
