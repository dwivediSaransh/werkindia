using IndiaWorks.Infrastructure.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace IndiaWorks.Infrastructure.Persistence.Configurations.E13;
public sealed class AdminAuditEntryConfiguration : IEntityTypeConfiguration<AdminAuditEntry>
{
    public void Configure(EntityTypeBuilder<AdminAuditEntry> b)
    {
        b.ToTable("AdminAuditEntries"); b.HasKey(x => x.Id);
        b.Property(x => x.Action).HasMaxLength(150); b.Property(x => x.Reason).HasMaxLength(1000);
        b.Property(x => x.CorrelationId).HasMaxLength(200); b.Property(x => x.Outcome).HasMaxLength(30); b.Property(x => x.ErrorCode).HasMaxLength(100);
        b.HasIndex(x => new { x.ActorUserAccountId, x.OccurredAt }); b.HasIndex(x => new { x.OrganisationId, x.OccurredAt }); b.HasIndex(x => x.CorrelationId);
    }
}
