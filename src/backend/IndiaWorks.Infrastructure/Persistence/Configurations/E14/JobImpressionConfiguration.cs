using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E14;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E14;

public sealed class JobImpressionConfiguration : IEntityTypeConfiguration<JobImpression>
{
    public void Configure(EntityTypeBuilder<JobImpression> builder)
    {
        builder.ToTable("JobImpressions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.Source)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.CandidateProfileId);
        builder.Property(x => x.SessionId);
        builder.Property(x => x.SearchRequestId);
        builder.Property(x => x.Position);
        builder.Property(x => x.PromotionId);

        builder.Property(x => x.ImpressedAt)
            .HasPrecision(3)
            .IsRequired();

        builder.HasOne<JobPosting>()
            .WithMany()
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<CandidateProfile>()
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.JobPostingId, x.ImpressedAt })
            .HasDatabaseName("IX_JobImpressions_Job_Time");

        builder.HasIndex(x => new { x.CandidateProfileId, x.ImpressedAt })
            .HasDatabaseName("IX_JobImpressions_Candidate_Time");
    }
}
