using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E07;

internal sealed class JobSearchProjectionConfiguration : IEntityTypeConfiguration<JobSearchProjection>
{
    public void Configure(EntityTypeBuilder<JobSearchProjection> builder)
    {
        builder.ToTable("JobSearchProjections");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.OrganisationId)
            .IsRequired();

        builder.Property(x => x.OrganisationName)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.IsOrganisationVerified)
            .IsRequired();

        builder.Property(x => x.SourceType)
            .HasMaxLength(50);

        builder.Property(x => x.DirectEmployer)
            .IsRequired();

        builder.Property(x => x.OrganisationIndustryCode)
            .HasMaxLength(50);

        builder.Property(x => x.EmployerSector)
            .HasMaxLength(100);

        builder.Property(x => x.EmployeeBand)
            .HasMaxLength(50);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(x => x.DescriptionSnippet)
            .HasMaxLength(1000);

        builder.Property(x => x.RoleName)
            .HasMaxLength(150);

        builder.Property(x => x.JobFamilyName)
            .HasMaxLength(150);

        builder.Property(x => x.SpecialisationName)
            .HasMaxLength(150);

        builder.Property(x => x.WorkContext)
            .HasMaxLength(100);

        builder.Property(x => x.WorkContextName)
            .HasMaxLength(150);

        builder.Property(x => x.WorkMode)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.EngagementMode)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ShiftType)
            .HasMaxLength(50);

        builder.Property(x => x.FresherFriendly)
            .IsRequired();

        builder.Property(x => x.MinEducationLevelCode)
            .HasMaxLength(50);

        builder.Property(x => x.MinSalary)
            .HasPrecision(18, 2);

        builder.Property(x => x.MaxSalary)
            .HasPrecision(18, 2);

        builder.Property(x => x.PayFrequency)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.Currency)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(x => x.HasBonus)
            .IsRequired();

        builder.Property(x => x.HasIncentive)
            .IsRequired();

        builder.Property(x => x.PrimaryCity)
            .HasMaxLength(100);

        builder.Property(x => x.PrimaryState)
            .HasMaxLength(100);

        builder.Property(x => x.Latitude)
            .HasPrecision(9, 6);

        builder.Property(x => x.Longitude)
            .HasPrecision(9, 6);

        builder.Property(x => x.Urgency)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.HasImmediateCall)
            .IsRequired();

        builder.Property(x => x.HasWhatsAppContact)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.PostedAt)
            .HasPrecision(3);

        builder.Property(x => x.ExpiresAt)
            .HasPrecision(3);

        builder.Property(x => x.LastRefreshedAt)
            .HasPrecision(3);

        builder.Property(x => x.CreatedAt)
            .HasPrecision(3)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasPrecision(3);

        // Indexes for high-throughput job search & filtering
        builder.HasIndex(x => x.JobPostingId).IsUnique();
        builder.HasIndex(x => x.OrganisationId);
        builder.HasIndex(x => x.RoleId);
        builder.HasIndex(x => x.SpecialisationId);
        builder.HasIndex(x => x.JobFamilyId);
        builder.HasIndex(x => x.WorkContextId);
        builder.HasIndex(x => x.PrimaryGeographyId);
        builder.HasIndex(x => new { x.Status, x.PostedAt });
        builder.HasIndex(x => new { x.Status, x.PrimaryGeographyId });
        builder.HasIndex(x => new { x.Status, x.RoleId });
        builder.HasIndex(x => new { x.Status, x.MinSalary, x.MaxSalary });
        builder.HasIndex(x => new { x.Status, x.LastRefreshedAt });
        builder.HasIndex(x => new { x.Status, x.WorkMode });
        builder.HasIndex(x => new { x.Status, x.Urgency });
        builder.HasIndex(x => new { x.Latitude, x.Longitude });
        builder.HasIndex(x => x.PrimaryCity);
    }
}
