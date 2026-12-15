using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E08;

public sealed class CandidateApplicationConfiguration : IEntityTypeConfiguration<CandidateApplication>
{
    public void Configure(EntityTypeBuilder<CandidateApplication> builder)
    {
        builder.ToTable("CandidateApplication", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsUnicode(false);

        builder.Property(x => x.Source)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsUnicode(false);

        builder.Property(x => x.AppliedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.LastStatusAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.WithdrawnAt)
            .HasPrecision(3);

        builder.Property(x => x.JobPostingVersion)
            .HasMaxLength(8);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.JobPosting)
            .WithMany()
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Snapshot)
            .WithOne(x => x.Application)
            .HasForeignKey<ApplicationSnapshot>(x => x.CandidateApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.RequirementAnswers)
            .WithOne(x => x.Application)
            .HasForeignKey(x => x.CandidateApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Events)
            .WithOne(x => x.Application)
            .HasForeignKey(x => x.CandidateApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Invariant: One application per candidate per job posting
        builder.HasIndex(x => new { x.CandidateProfileId, x.JobPostingId })
            .IsUnique()
            .HasDatabaseName("UQ_CandidateApplication");

        builder.HasIndex(x => new { x.CandidateProfileId, x.AppliedAt })
            .HasDatabaseName("IX_CandidateApplication_Candidate_Time");

        builder.HasIndex(x => new { x.JobPostingId, x.Status, x.AppliedAt })
            .HasDatabaseName("IX_CandidateApplication_Job_Status_Time");
    }
}
