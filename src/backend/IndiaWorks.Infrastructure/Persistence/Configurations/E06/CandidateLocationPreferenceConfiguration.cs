using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E06;

internal sealed class CandidateLocationPreferenceConfiguration : IEntityTypeConfiguration<CandidateLocationPreference>
{
    public void Configure(EntityTypeBuilder<CandidateLocationPreference> builder)
    {
        builder.ToTable("CandidateLocationPreferences", table =>
        {
            table.HasCheckConstraint(
                "CK_CandidateLocationPreferences_RadiusKm",
                "[RadiusKm] IS NULL OR ([RadiusKm] >= 0 AND [RadiusKm] <= 500)");
            table.HasCheckConstraint(
                "CK_CandidateLocationPreferences_Priority",
                "[Priority] >= 1");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.GeographyId)
            .IsRequired();

        builder.Property(x => x.RadiusKm)
            .HasPrecision(8, 2)
            .IsRequired(false);

        builder.Property(x => x.Priority)
            .IsRequired()
            .HasDefaultValue(1);

        builder.Property(x => x.IsCurrentLocation)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.WillingToRelocateHere)
            .IsRequired(false);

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

        builder.HasOne(x => x.Geography)
            .WithMany()
            .HasForeignKey(x => x.GeographyId)
            .OnDelete(DeleteBehavior.Restrict);

        // A candidate declares a given geography at most once.
        builder.HasIndex(x => new { x.CandidateProfileId, x.GeographyId })
            .IsUnique()
            .HasDatabaseName("UX_CandidateLocationPreferences_Profile_Geography");

        // At most one current location per candidate profile.
        builder.HasIndex(x => x.CandidateProfileId)
            .IsUnique()
            .HasFilter("[IsCurrentLocation] = 1")
            .HasDatabaseName("UX_CandidateLocationPreferences_Profile_Current");

        // Candidate geo/radius search prefilter.
        builder.HasIndex(x => new { x.GeographyId, x.CandidateProfileId })
            .HasDatabaseName("IX_CandidateLocationPreferences_Geography_Profile");

        builder.HasIndex(x => new { x.CandidateProfileId, x.Priority })
            .HasDatabaseName("IX_CandidateLocationPreferences_Profile_Priority");
    }
}
