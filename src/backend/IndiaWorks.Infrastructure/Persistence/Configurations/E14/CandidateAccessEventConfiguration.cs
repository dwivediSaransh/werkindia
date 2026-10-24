using IndiaWorks.Domain.E14;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E14;

public sealed class CandidateAccessEventConfiguration : IEntityTypeConfiguration<CandidateAccessEvent>
{
    public void Configure(EntityTypeBuilder<CandidateAccessEvent> builder)
    {
        builder.ToTable("CandidateAccessEvent", "dbo");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.OrganisationId).IsRequired();
        builder.Property(e => e.EmployerUserAccountId).IsRequired();
        builder.Property(e => e.CandidateProfileId).IsRequired();
        builder.Property(e => e.Action).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(e => e.CorrelationId).HasMaxLength(100);
        builder.Property(e => e.OccurredAt).IsRequired();

        builder.HasIndex(e => new { e.CandidateProfileId, e.OccurredAt });
        builder.HasIndex(e => new { e.OrganisationId, e.OccurredAt });
    }
}
