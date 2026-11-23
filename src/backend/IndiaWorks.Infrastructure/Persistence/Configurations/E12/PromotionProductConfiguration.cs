using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E12;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E12;

internal sealed class PromotionProductConfiguration : IEntityTypeConfiguration<PromotionProduct>
{
    public void Configure(EntityTypeBuilder<PromotionProduct> builder)
    {
        builder.ToTable("PromotionProducts");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.PlacementType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Duration)
            .IsRequired();

        builder.Property(x => x.CreditCost)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(x => x.BoundedMaxBoost)
            .IsRequired();

        builder.Property(x => x.StartDate)
            .IsRequired(false)
            .HasPrecision(3);

        builder.Property(x => x.EndDate)
            .IsRequired(false)
            .HasPrecision(3);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
    }
}