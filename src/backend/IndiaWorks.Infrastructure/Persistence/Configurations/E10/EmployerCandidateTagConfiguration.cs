using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E10;

public sealed class EmployerCandidateTagConfiguration : IEntityTypeConfiguration<EmployerCandidateTag>
{
    public void Configure(EntityTypeBuilder<EmployerCandidateTag> builder)
    {
        builder.ToTable("EmployerCandidateTag", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganisationId)
            .IsRequired();

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(EmployerCandidateTag.MaxNameLength);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.Organisation)
            .WithMany()
            .HasForeignKey(x => x.OrganisationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.OrganisationId, x.Name })
            .IsUnique()
            .HasDatabaseName("UQ_EmpCandidateTag");
    }
}
