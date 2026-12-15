using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E06;

internal sealed class CandidateOccupationConfiguration : IEntityTypeConfiguration<CandidateOccupation>
{
    public void Configure(EntityTypeBuilder<CandidateOccupation> builder)
    {
        builder.ToTable("CandidateOccupations");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.RoleId)
            .IsRequired();

        builder.Property(x => x.SpecialisationId)
            .IsRequired(false);

        builder.Property(x => x.IsPrimary)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.IsCurrent)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.ExperienceMonths)
            .IsRequired()
            .HasDefaultValue(0);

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

        builder.HasOne(x => x.Role)
            .WithMany()
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Specialisation)
            .WithMany()
            .HasForeignKey(x => x.SpecialisationId)
            .OnDelete(DeleteBehavior.Restrict);

        // At most one primary occupation per candidate profile.
        builder.HasIndex(x => x.CandidateProfileId)
            .IsUnique()
            .HasFilter("[IsPrimary] = 1")
            .HasDatabaseName("UX_CandidateOccupations_Profile_Primary");

        // A candidate records a given role at most once when no specialisation is set.
        builder.HasIndex(x => new { x.CandidateProfileId, x.RoleId })
            .IsUnique()
            .HasFilter("[SpecialisationId] IS NULL")
            .HasDatabaseName("UX_CandidateOccupations_Profile_Role_NoSpec");

        // A candidate records a given role/specialisation pair at most once.
        builder.HasIndex(x => new { x.CandidateProfileId, x.RoleId, x.SpecialisationId })
            .IsUnique()
            .HasFilter("[SpecialisationId] IS NOT NULL")
            .HasDatabaseName("UX_CandidateOccupations_Profile_Role_Spec");

        builder.HasIndex(x => new { x.CandidateProfileId, x.IsPrimary })
            .HasDatabaseName("IX_CandidateOccupations_Profile_IsPrimary");

        builder.HasIndex(x => x.RoleId)
            .HasDatabaseName("IX_CandidateOccupations_RoleId");

        builder.HasIndex(x => x.SpecialisationId)
            .HasDatabaseName("IX_CandidateOccupations_SpecialisationId");
    }
}
