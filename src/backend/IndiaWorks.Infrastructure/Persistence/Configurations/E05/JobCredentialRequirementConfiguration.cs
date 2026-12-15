using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobCredentialRequirementConfiguration : IEntityTypeConfiguration<JobCredentialRequirement>
{
    public void Configure(EntityTypeBuilder<JobCredentialRequirement> builder)
    {
        builder.ToTable("JobCredentialRequirements");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.CredentialTypeId)
            .IsRequired();

        builder.Property(x => x.Level)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.ApplicationGate)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobCredentialRequirements)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.CredentialType)
            .WithMany()
            .HasForeignKey(x => x.CredentialTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobCredentialRequirements_JobPostingId");

        builder.HasIndex(x => x.CredentialTypeId)
            .HasDatabaseName("IX_JobCredentialRequirements_CredentialTypeId");
    }
}
