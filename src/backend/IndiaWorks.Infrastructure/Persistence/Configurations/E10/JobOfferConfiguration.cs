using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E10;

public sealed class JobOfferConfiguration : IEntityTypeConfiguration<JobOffer>
{
    public void Configure(EntityTypeBuilder<JobOffer> builder)
    {
        builder.ToTable("JobOffer", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CandidateApplicationId)
            .IsRequired();

        builder.Property(x => x.OrganisationId)
            .IsRequired();

        builder.Property(x => x.CreatedByUserAccountId)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(JobOffer.MaxStatusLength)
            .IsUnicode(false);

        builder.Property(x => x.OfferedCompensationJson)
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.ProposedStartDate)
            .HasColumnType("date");

        builder.Property(x => x.ExpiresAt)
            .HasPrecision(3);

        builder.Property(x => x.SentAt)
            .HasPrecision(3);

        builder.Property(x => x.RespondedAt)
            .HasPrecision(3);

        builder.Property(x => x.Notes)
            .HasMaxLength(JobOffer.MaxNotesLength);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .HasPrecision(3);

        builder.HasOne(x => x.CandidateApplication)
            .WithMany()
            .HasForeignKey(x => x.CandidateApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Organisation)
            .WithMany()
            .HasForeignKey(x => x.OrganisationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CreatedByUserAccount)
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.CandidateApplicationId, x.Status })
            .HasDatabaseName("IX_JobOffer_App_Status");

        builder.HasIndex(x => new { x.OrganisationId, x.Status })
            .HasDatabaseName("IX_JobOffer_Org_Status");
    }
}
