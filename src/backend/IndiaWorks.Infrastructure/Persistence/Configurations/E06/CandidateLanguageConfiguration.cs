using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E06;

internal sealed class CandidateLanguageConfiguration : IEntityTypeConfiguration<CandidateLanguage>
{
    public void Configure(EntityTypeBuilder<CandidateLanguage> builder)
    {
        builder.ToTable("CandidateLanguages");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.LanguageCode)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(x => x.SpeakingLevel)
            .IsRequired(false)
            .HasMaxLength(20);

        builder.Property(x => x.ReadingLevel)
            .IsRequired(false)
            .HasMaxLength(20);

        builder.Property(x => x.WritingLevel)
            .IsRequired(false)
            .HasMaxLength(20);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        // A candidate records a given language at most once.
        builder.HasIndex(x => new { x.CandidateProfileId, x.LanguageCode })
            .IsUnique()
            .HasDatabaseName("UX_CandidateLanguages_Profile_Language");

        builder.HasIndex(x => x.LanguageCode)
            .HasDatabaseName("IX_CandidateLanguages_LanguageCode");
    }
}
