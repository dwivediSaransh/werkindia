using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobInterviewWindowConfiguration : IEntityTypeConfiguration<JobInterviewWindow>
{
    public void Configure(EntityTypeBuilder<JobInterviewWindow> builder)
    {
        builder.ToTable("JobInterviewWindows");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.InterviewType)
            .IsRequired();

        builder.Property(x => x.InterviewDate)
            .IsRequired();

        builder.Property(x => x.WindowStartTime)
            .IsRequired(false)
            .HasPrecision(0);

        builder.Property(x => x.WindowEndTime)
            .IsRequired(false)
            .HasPrecision(0);

        builder.Property(x => x.GeographyId)
            .IsRequired(false);

        builder.Property(x => x.AddressLine1)
            .HasMaxLength(250)
            .IsRequired(false);

        builder.Property(x => x.AddressLine2)
            .HasMaxLength(250)
            .IsRequired(false);

        builder.Property(x => x.PostalCode)
            .HasMaxLength(12)
            .IsRequired(false);

        builder.Property(x => x.Instructions)
            .HasMaxLength(2000)
            .IsRequired(false);

        builder.Property(x => x.AddressVisibility)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(AddressVisibility.OrganisationOnly);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobInterviewWindows)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Geography)
            .WithMany()
            .HasForeignKey(x => x.GeographyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobInterviewWindows_JobPostingId");

        builder.HasIndex(x => x.GeographyId)
            .HasDatabaseName("IX_JobInterviewWindows_GeographyId");
    }
}
