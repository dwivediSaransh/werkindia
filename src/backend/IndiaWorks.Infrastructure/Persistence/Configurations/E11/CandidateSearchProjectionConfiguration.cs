using IndiaWorks.Domain.E11;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E11;

internal sealed class CandidateSearchProjectionConfiguration : IEntityTypeConfiguration<CandidateSearchProjection>
{
    public void Configure(EntityTypeBuilder<CandidateSearchProjection> builder)
    {
        builder.ToTable("CandidateSearchProjections", "dbo");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.UserAccountId)
            .IsRequired();

        builder.Property(x => x.DisplayName)
            .HasMaxLength(200);

        builder.Property(x => x.ProfileStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.VisibilityStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.DiscoverabilityStatus)
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired();

        builder.Property(x => x.IsSearchable)
            .IsRequired();

        builder.Property(x => x.RoleName)
            .HasMaxLength(150);

        builder.Property(x => x.JobFamilyName)
            .HasMaxLength(150);

        builder.Property(x => x.SpecialisationName)
            .HasMaxLength(150);

        builder.Property(x => x.ExperienceMonths)
            .IsRequired();

        builder.Property(x => x.CurrentSalary)
            .HasPrecision(18, 2);

        builder.Property(x => x.ExpectedSalary)
            .HasPrecision(18, 2);

        builder.Property(x => x.Currency)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.City)
            .HasMaxLength(100);

        builder.Property(x => x.State)
            .HasMaxLength(100);

        builder.Property(x => x.District)
            .HasMaxLength(100);

        builder.Property(x => x.Pincode)
            .HasMaxLength(20);

        builder.Property(x => x.Latitude)
            .HasPrecision(9, 6);

        builder.Property(x => x.Longitude)
            .HasPrecision(9, 6);

        builder.Property(x => x.PreferredWorkMode)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.PreferredEngagementMode)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(x => x.HighestEducationLevel)
            .HasMaxLength(100);

        builder.Property(x => x.EducationFieldOfStudy)
            .HasMaxLength(150);

        builder.Property(x => x.VerificationFlagsCsv)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(x => x.CandidateProfileId)
            .IsUnique()
            .HasDatabaseName("IX_CandidateSearchProjections_CandidateProfileId");

        builder.HasIndex(x => new { x.IsSearchable, x.RoleId, x.ExperienceMonths })
            .HasDatabaseName("IX_CandidateSearchProjections_Searchable_Role_Exp");

        builder.HasIndex(x => new { x.IsSearchable, x.City, x.State })
            .HasDatabaseName("IX_CandidateSearchProjections_Searchable_Location");
    }
}
