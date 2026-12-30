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
            .HasMaxLength(JobShareLink.ChannelMaxLength)
            .IsUnicode(false);

        builder.Property(x => x.AttributionTokenHash)
            .HasField("_attributionTokenHash")
            .IsRequired()
            .HasMaxLength(JobShareLink.AttributionHashLength);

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
