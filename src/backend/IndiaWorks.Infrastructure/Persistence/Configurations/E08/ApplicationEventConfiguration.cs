using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E08;

public sealed class ApplicationEventConfiguration : IEntityTypeConfiguration<ApplicationEvent>
{
    public void Configure(EntityTypeBuilder<ApplicationEvent> builder)
    {
        builder.ToTable("ApplicationEvent", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.EventType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(40)
            .IsUnicode(false);

        builder.Property(x => x.ActorType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(x => x.DetailsJson)
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.OccurredAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.Application)
            .WithMany(x => x.Events)
            .HasForeignKey(x => x.CandidateApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.CandidateApplicationId, x.OccurredAt })
            .HasDatabaseName("IX_ApplicationEvent_App_Time");
    }
}
