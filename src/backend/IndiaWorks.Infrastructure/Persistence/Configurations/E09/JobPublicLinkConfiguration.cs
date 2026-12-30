using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E09;

public sealed class JobPublicLinkConfiguration : IEntityTypeConfiguration<JobPublicLink>
{
    public void Configure(EntityTypeBuilder<JobPublicLink> builder)
    {
        builder.ToTable("JobPublicLink", "dbo");

        builder.HasKey(x => x.JobPostingId);

        builder.Property(x => x.PublicCode)
            .IsRequired()
            .HasMaxLength(JobPublicLink.PublicCodeMaxLength)
            .IsUnicode(false);

        builder.HasIndex(x => x.PublicCode)
            .IsUnique()
            .HasDatabaseName("UQ_JobPublicLink_Code");

        builder.Property(x => x.Slug)
            .HasMaxLength(JobPublicLink.SlugMaxLength)
            .IsUnicode(true);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.JobPosting)
            .WithOne()
            .HasForeignKey<JobPublicLink>(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
