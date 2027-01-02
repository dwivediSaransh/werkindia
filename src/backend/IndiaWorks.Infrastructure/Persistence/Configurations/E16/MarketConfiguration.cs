using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E16;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E16;

internal sealed class MarketConfiguration : IEntityTypeConfiguration<Market>
{
    public void Configure(EntityTypeBuilder<Market> builder)
    {
        builder.ToTable("Markets", "dbo");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.CountryCode)
            .HasMaxLength(2)
            .IsRequired();
        builder.Property(x => x.Currency)
            .HasMaxLength(3)
            .IsRequired();
        builder.Property(x => x.Locale)
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(x => x.TimeZone)
            .HasMaxLength(64)
            .IsRequired();
        builder.Property(x => x.ProviderCode)
            .HasMaxLength(30)
            .IsRequired();
        builder.Property(x => x.Enabled)
            .IsRequired();
        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);
        builder.Property(x => x.UpdatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasIndex(x => x.CountryCode)
            .IsUnique()
            .HasDatabaseName("UX_Markets_CountryCode");
        builder.HasIndex(x => x.GeographyId)
            .HasDatabaseName("IX_Markets_GeographyId");

        builder.HasOne<Geography>()
            .WithMany()
            .HasForeignKey(x => x.GeographyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable("Markets", "dbo", t =>
        {
            t.HasCheckConstraint(
                "CK_Markets_CountryCode",
                "[CountryCode] LIKE '[A-Z][A-Z]'");
            t.HasCheckConstraint(
                "CK_Markets_Currency",
                "[Currency] LIKE '[A-Z][A-Z][A-Z]'");
        });
    }
}
