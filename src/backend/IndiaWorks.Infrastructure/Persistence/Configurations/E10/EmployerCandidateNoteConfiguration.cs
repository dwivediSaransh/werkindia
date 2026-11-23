using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E10;

public sealed class EmployerCandidateNoteConfiguration : IEntityTypeConfiguration<EmployerCandidateNote>
{
    public void Configure(EntityTypeBuilder<EmployerCandidateNote> builder)
    {
        builder.ToTable("EmployerCandidateNote", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.EmployerCandidateRelationshipId)
            .IsRequired();

        builder.Property(x => x.AuthorUserAccountId)
            .IsRequired();

        builder.Property(x => x.Note)
            .IsRequired()
            .HasMaxLength(EmployerCandidateNote.MaxNoteLength);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.Relationship)
            .WithMany(x => x.Notes)
            .HasForeignKey(x => x.EmployerCandidateRelationshipId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.AuthorUserAccount)
            .WithMany()
            .HasForeignKey(x => x.AuthorUserAccountId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.EmployerCandidateRelationshipId, x.CreatedAt })
            .HasDatabaseName("IX_EmpCandidateNote_Rel_Created");
    }
}
