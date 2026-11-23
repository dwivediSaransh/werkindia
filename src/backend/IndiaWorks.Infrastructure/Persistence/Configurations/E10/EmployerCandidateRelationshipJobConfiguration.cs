using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E10;

public sealed class EmployerCandidateRelationshipJobConfiguration : IEntityTypeConfiguration<EmployerCandidateRelationshipJob>
{
    public void Configure(EntityTypeBuilder<EmployerCandidateRelationshipJob> builder)
    {
        builder.ToTable("EmployerCandidateRelationshipJob", "dbo");

        builder.HasKey(x => new { x.EmployerCandidateRelationshipId, x.JobPostingId });

        builder.Property(x => x.EmployerCandidateRelationshipId)
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.CandidateApplicationId);

        builder.Property(x => x.LinkedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.Relationship)
            .WithMany(x => x.LinkedJobs)
            .HasForeignKey(x => x.EmployerCandidateRelationshipId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.JobPosting)
            .WithMany()
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.CandidateApplication)
            .WithMany()
            .HasForeignKey(x => x.CandidateApplicationId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
