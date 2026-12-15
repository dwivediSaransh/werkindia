using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobContactWindowConfiguration : IEntityTypeConfiguration<JobContactWindow>
{
    public void Configure(EntityTypeBuilder<JobContactWindow> builder)
    {
        builder.ToTable("JobContactWindows");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.WindowStartTime)
            .IsRequired(false)
            .HasPrecision(0);

        builder.Property(x => x.WindowEndTime)
            .IsRequired(false)
            .HasPrecision(0);

        builder.Property(x => x.IsCallAllowed).IsRequired();
        builder.Property(x => x.IsWhatsappAllowed).IsRequired();
        builder.Property(x => x.IsSmsAllowed).IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobContactWindows)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobContactWindows_JobPostingId");
    }
}
