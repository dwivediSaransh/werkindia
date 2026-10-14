using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E08;

public sealed class ApplicationRequirementAnswerConfiguration : IEntityTypeConfiguration<ApplicationRequirementAnswer>
{
    public void Configure(EntityTypeBuilder<ApplicationRequirementAnswer> builder)
    {
        builder.ToTable("ApplicationRequirementAnswer", "dbo");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RequirementType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsUnicode(false);

        builder.Property(x => x.RequirementKey)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(x => x.AnswerJson)
            .HasColumnType("nvarchar(max)");

        builder.Property(x => x.EvaluationStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsUnicode(false);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.Application)
            .WithMany(x => x.RequirementAnswers)
            .HasForeignKey(x => x.CandidateApplicationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.CandidateApplicationId, x.RequirementType })
            .HasDatabaseName("IX_ApplicationAnswer_Application");
    }
}
