using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E05;

internal sealed class BonusComponentConfiguration : IEntityTypeConfiguration<BonusComponent>
{
    public void Configure(EntityTypeBuilder<BonusComponent> builder)
    {
        builder.ToTable("BonusComponents");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.Property(x => x.CompensationPackageId)
            .IsRequired();

        builder.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.Amount)
            .IsRequired(false)
            .HasPrecision(18, 2);

        builder.Property(x => x.PercentOfGross)
            .IsRequired(false)
            .HasPrecision(5, 2);

        builder.Property(x => x.CreatedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.Property(x => x.UpdatedAt)
            .IsRequired(false)
            .HasPrecision(3);

        builder.HasOne(x => x.CompensationPackage)
            .WithMany()
            .HasForeignKey(x => x.CompensationPackageId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.CompensationPackageId)
            .HasDatabaseName("IX_BonusComponents_CompensationPackageId");
    }
}