using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E10;

public sealed class EmployerCandidateTagAssignmentConfiguration : IEntityTypeConfiguration<EmployerCandidateTagAssignment>
{
    public void Configure(EntityTypeBuilder<EmployerCandidateTagAssignment> builder)
    {
        builder.ToTable("EmployerCandidateTagAssignment", "dbo");

        builder.HasKey(x => new { x.EmployerCandidateRelationshipId, x.EmployerCandidateTagId });

        builder.Property(x => x.EmployerCandidateRelationshipId)
            .IsRequired();

        builder.Property(x => x.EmployerCandidateTagId)
            .IsRequired();

        builder.Property(x => x.AssignedByUserAccountId)
            .IsRequired();

        builder.Property(x => x.AssignedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.Relationship)
            .WithMany(x => x.TagAssignments)
            .HasForeignKey(x => x.EmployerCandidateRelationshipId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Tag)
            .WithMany(x => x.Assignments)
            .HasForeignKey(x => x.EmployerCandidateTagId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.AssignedByUserAccount)
            .WithMany()
            .HasForeignKey(x => x.AssignedByUserAccountId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
