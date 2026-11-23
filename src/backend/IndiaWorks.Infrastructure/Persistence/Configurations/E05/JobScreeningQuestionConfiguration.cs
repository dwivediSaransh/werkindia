using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class JobScreeningQuestionConfiguration : IEntityTypeConfiguration<JobScreeningQuestion>
{
    public void Configure(EntityTypeBuilder<JobScreeningQuestion> builder)
    {
        builder.ToTable("JobScreeningQuestions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired();

        builder.Property(x => x.QuestionText)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(x => x.IsRequired).IsRequired();

        builder.Property(x => x.Options)
            .IsRequired(false)
            .HasMaxLength(4000);

        builder.Property(x => x.Gate)
            .IsRequired(false)
            .HasMaxLength(50);

        builder.Property(x => x.DisplayOrder).IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.JobPosting)
            .WithMany(x => x.JobScreeningQuestions)
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.JobPostingId)
            .HasDatabaseName("IX_JobScreeningQuestions_JobPostingId");

        builder.HasIndex(x => x.DisplayOrder)
            .HasDatabaseName("IX_JobScreeningQuestions_DisplayOrder");
    }
}
