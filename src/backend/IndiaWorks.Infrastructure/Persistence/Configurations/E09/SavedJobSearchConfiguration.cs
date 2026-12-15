using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E09;

public sealed class SavedJobSearchConfiguration : IEntityTypeConfiguration<SavedJobSearch>
{
    public void Configure(EntityTypeBuilder<SavedJobSearch> builder)
    {
        builder.ToTable("SavedJobSearch", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasMaxLength(150);

        builder.Property(x => x.FilterSchemaVersion)
            .IsRequired()
            .HasDefaultValue((short)2);

        builder.Property(x => x.FilterJson)
            .IsRequired();

        builder.Property(x => x.SortCode)
            .HasMaxLength(30)
            .IsUnicode(false);

        builder.Property(x => x.IsDefault)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.CandidateProfileId, x.UpdatedAt })
            .HasDatabaseName("IX_SavedJobSearch_Candidate");

        builder.HasIndex(x => new { x.CandidateProfileId, x.Name })
            .IsUnique()
            .HasFilter("[Name] IS NOT NULL")
            .HasDatabaseName("UQ_SavedJobSearch_Candidate_Name");
    }
}
