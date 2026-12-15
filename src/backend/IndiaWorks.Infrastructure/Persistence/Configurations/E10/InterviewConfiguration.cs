using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E10;

public sealed class InterviewConfiguration : IEntityTypeConfiguration<Interview>
{
    public void Configure(EntityTypeBuilder<Interview> builder)
    {
        builder.ToTable("Interview", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.CandidateApplicationId)
            .IsRequired();

        builder.Property(x => x.OrganisationId)
            .IsRequired();

        builder.Property(x => x.ScheduledByUserAccountId)
            .IsRequired();

        builder.Property(x => x.InterviewType)
            .IsRequired()
            .HasMaxLength(Interview.MaxInterviewTypeLength)
            .IsUnicode(false);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasMaxLength(Interview.MaxStatusLength)
            .IsUnicode(false);

        builder.Property(x => x.ScheduledStartAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.ScheduledEndAt)
            .HasPrecision(3);

        builder.Property(x => x.TimeZoneId)
            .HasMaxLength(Interview.MaxTimeZoneIdLength)
            .IsUnicode(false);

        builder.Property(x => x.LocationText)
            .HasMaxLength(Interview.MaxLocationTextLength);

        builder.Property(x => x.MeetingUrlEncrypted)
            .HasColumnType("varbinary(max)");

        builder.Property(x => x.Outcome)
            .HasMaxLength(Interview.MaxOutcomeLength)
            .IsUnicode(false);

        builder.Property(x => x.Notes)
            .HasMaxLength(Interview.MaxNotesLength);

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

        builder.HasOne(x => x.ScheduledByUserAccount)
            .WithMany()
            .HasForeignKey(x => x.ScheduledByUserAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.CandidateApplicationId, x.ScheduledStartAt })
            .HasDatabaseName("IX_Interview_App_Start");

        builder.HasIndex(x => new { x.OrganisationId, x.ScheduledStartAt })
            .HasDatabaseName("IX_Interview_Org_Start");

        builder.HasIndex(x => new { x.OrganisationId, x.Status })
            .HasDatabaseName("IX_Interview_Org_Status");
    }
}
