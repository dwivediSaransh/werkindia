using IndiaWorks.Domain.E14;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E14;

public sealed class ApplicationFunnelEventConfiguration : IEntityTypeConfiguration<ApplicationFunnelEvent>
{
    public void Configure(EntityTypeBuilder<ApplicationFunnelEvent> builder)
    {
        builder.ToTable("ApplicationFunnelEvent", "dbo");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.JobPostingId).IsRequired();
        builder.Property(e => e.OrganisationId).IsRequired();
        builder.Property(e => e.CandidateProfileId).IsRequired();
        builder.Property(e => e.Stage).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(e => e.Source).HasMaxLength(50);
        builder.Property(e => e.OccurredAt).IsRequired();

        builder.HasIndex(e => new { e.JobPostingId, e.OccurredAt });
        builder.HasIndex(e => new { e.OrganisationId, e.OccurredAt });
        builder.HasIndex(e => new { e.CandidateProfileId, e.OccurredAt });
    }
}
