using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobLanguageRequirementConfiguration : IEntityTypeConfiguration<JobLanguageRequirement>
{
    public void Configure(EntityTypeBuilder<JobLanguageRequirement> builder)
    {
        builder.ToTable("JobLanguageRequirements");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.LanguageCode)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(x => x.MinProficiency).HasMaxLength(20);

        builder.Property(x => x.Level)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ApplicationGate)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobLanguageRequirements)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobLanguageRequirements_JobPostingId");

        builder.HasIndex(x => x.LanguageCode)
            .HasDatabaseName("IX_JobLanguageRequirements_LanguageCode");
    }
}
