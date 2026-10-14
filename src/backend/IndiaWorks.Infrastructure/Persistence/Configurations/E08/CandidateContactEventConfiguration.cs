using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E08;

public sealed class CandidateContactEventConfiguration : IEntityTypeConfiguration<CandidateContactEvent>
{
    public void Configure(EntityTypeBuilder<CandidateContactEvent> builder)
    {
        builder.ToTable("CandidateContactEvent", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Channel)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(x => x.Outcome)
            .HasMaxLength(50);

        builder.Property(x => x.OccurredAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.JobPosting)
            .WithMany()
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CandidateApplication)
            .WithMany()
            .HasForeignKey(x => x.CandidateApplicationId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(x => new { x.CandidateProfileId, x.OccurredAt })
            .HasDatabaseName("IX_CandidateContact_Candidate_Time");
    }
}
