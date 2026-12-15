using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E14;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E14;

public sealed class JobSearchEventConfiguration : IEntityTypeConfiguration<JobSearchEvent>
{
    public void Configure(EntityTypeBuilder<JobSearchEvent> builder)
    {
        builder.ToTable("JobSearchEvents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.FilterSchemaVersion)
            .HasDefaultValue((short)2)
            .IsRequired();

        builder.Property(x => x.FilterHash)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.QueryTextHash)
            .HasMaxLength(32);

        builder.Property(x => x.SortCode)
            .HasMaxLength(30);

        builder.Property(x => x.SearchIndexVersion)
            .HasMaxLength(40);

        builder.Property(x => x.SearchedAt)
            .HasPrecision(3)
            .IsRequired();

        builder.HasOne<CandidateProfile>()
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Geography>()
            .WithMany()
            .HasForeignKey(x => x.GeographyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.CandidateProfileId, x.SearchedAt })
            .HasDatabaseName("IX_JobSearchEvents_Candidate_Time");
    }
}
