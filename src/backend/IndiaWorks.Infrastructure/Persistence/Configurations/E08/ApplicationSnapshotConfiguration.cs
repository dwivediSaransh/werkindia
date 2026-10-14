using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E08;

public sealed class ApplicationSnapshotConfiguration : IEntityTypeConfiguration<ApplicationSnapshot>
{
    public void Configure(EntityTypeBuilder<ApplicationSnapshot> builder)
    {
        builder.ToTable("ApplicationSnapshot", "dbo");

        builder.HasKey(x => x.CandidateApplicationId);

        builder.Property(x => x.CandidateSnapshotJson)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.JobSnapshotJson)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.Application)
            .WithOne(x => x.Snapshot)
            .HasForeignKey<ApplicationSnapshot>(x => x.CandidateApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
