using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobPostingRoleConfiguration : IEntityTypeConfiguration<JobPostingRole>
{
    public void Configure(EntityTypeBuilder<JobPostingRole> builder)
    {
        builder.ToTable("JobPostingRole");
        builder.HasKey(x => new { x.JobPostingId, x.RoleId });

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.RoleId)
            .IsRequired();

        builder.Property(x => x.SpecialisationId)
            .IsRequired(false);

        builder.Property(x => x.WorkContextId)
            .IsRequired(false);

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobPostingRole)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Role)
            .WithMany()
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Specialisation)
            .WithMany()
            .HasForeignKey(x => x.SpecialisationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.WorkContext)
            .WithMany()
            .HasForeignKey(x => x.WorkContextId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.RoleId)
            .HasDatabaseName("IX_JobPostingRole_RoleId");

        builder.HasIndex(x => x.SpecialisationId)
            .HasDatabaseName("IX_JobPostingRole_SpecialisationId");

        builder.HasIndex(x => x.WorkContextId)
            .HasDatabaseName("IX_JobPostingRole_WorkContextId");
    }
}
