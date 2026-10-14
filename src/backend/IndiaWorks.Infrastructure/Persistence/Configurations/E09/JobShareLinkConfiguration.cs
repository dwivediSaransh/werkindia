using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E09;

public sealed class JobShareLinkConfiguration : IEntityTypeConfiguration<JobShareLink>
{
    public void Configure(EntityTypeBuilder<JobShareLink> builder)
    {
        builder.ToTable("JobShareLink", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(x => x.AttributionTokenHash)
            .IsRequired()
            .HasMaxLength(32);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.IsRevoked)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasOne(x => x.JobPosting)
            .WithMany()
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => new { x.JobPostingId, x.CreatedAt })
            .HasDatabaseName("IX_JobShareLink_Job");
    }
}
