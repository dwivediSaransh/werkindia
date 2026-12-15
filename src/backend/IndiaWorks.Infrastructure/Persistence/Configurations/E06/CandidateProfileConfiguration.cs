using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E06;

public sealed class CandidateProfileConfiguration : IEntityTypeConfiguration<CandidateProfile>
{
    public void Configure(EntityTypeBuilder<CandidateProfile> builder)
    {
        builder.ToTable("CandidateProfiles", table =>
        {
            // Only the approved PRIVATE / APPLIED_ONLY / SEARCHABLE_VERIFIED_EMPLOYERS values may
            // be persisted, so an unknown discoverability value fails closed at the database.
            table.HasCheckConstraint(
                "CK_CandidateProfiles_DiscoverabilityStatus",
                "[DiscoverabilityStatus] IN ('Private','AppliedJobsOnly','SearchableVerifiedEmployers')");
        });
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.UserAccountId)
            .IsRequired();

        builder.Property(x => x.DisplayName)
            .HasMaxLength(200)
            .IsRequired(false);

        builder.Property(x => x.ProfileStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.VisibilityStatus)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        // Approved CandidateProfile.DiscoverabilityStatus column, persisted as text so the stored
        // value matches the GraphQL CandidateDiscoverability contract.
        builder.Property(x => x.DiscoverabilityStatus)
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsRequired()
            .HasDefaultValue(CandidateDiscoverability.AppliedJobsOnly);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Candidate profile belongs to exactly one user account. The relationship is declared
        // explicitly so the approved CandidateProfile.UserAccountId contract is enforced by a real
        // foreign key instead of remaining an unenforced column.
        //
        // Delete behavior is Restrict: the approved relationship intent declares this foreign key
        // with no ON DELETE clause (engine default NO ACTION), and cascading from the user account
        // would silently delete the candidate profile together with its occupations, education,
        // skills, credentials, preferences and consent history.
        builder.HasOne<UserAccount>()
            .WithMany()
            .HasForeignKey(x => x.UserAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.UserAccountId)
            .IsUnique()
            .HasDatabaseName("UX_CandidateProfiles_UserAccountId");

        builder.HasIndex(x => x.ProfileStatus)
            .HasDatabaseName("IX_CandidateProfiles_ProfileStatus");

        // Privacy index: candidate search projections filter on discoverability before any
        // commercial/entitlement check runs.
        builder.HasIndex(x => x.DiscoverabilityStatus)
            .HasDatabaseName("IX_CandidateProfiles_DiscoverabilityStatus");
    }
}
