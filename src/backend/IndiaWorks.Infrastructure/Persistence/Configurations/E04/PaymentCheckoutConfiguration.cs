using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E02;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace IndiaWorks.Infrastructure.Persistence.Configurations.E04;
public sealed class PaymentCheckoutConfiguration : IEntityTypeConfiguration<PaymentCheckout>
{
    public void Configure(EntityTypeBuilder<PaymentCheckout> b)
    {
        b.ToTable("PaymentCheckouts"); b.HasKey(x => x.Id);
        b.Property(x => x.Amount).HasPrecision(18, 2); b.Property(x => x.Currency).HasMaxLength(3);
        b.Property(x => x.Status).HasMaxLength(20); b.Property(x => x.ErrorCode).HasMaxLength(80);
        b.Property(x => x.ProviderLinkId).HasMaxLength(100); b.Property(x => x.ProviderPaymentId).HasMaxLength(100);
        b.Property(x => x.CheckoutUrl).HasMaxLength(500); b.Property(x => x.RowVersion).IsRowVersion();
        b.HasIndex(x => new { x.OrganisationId, x.Status });
        b.HasIndex(x => x.ProviderLinkId).IsUnique().HasFilter("[ProviderLinkId] IS NOT NULL");
        b.HasIndex(x => x.ProviderPaymentId).IsUnique().HasFilter("[ProviderPaymentId] IS NOT NULL");
        b.HasOne<Organisation>().WithMany().HasForeignKey(x => x.OrganisationId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<SubscriptionPlanVersion>().WithMany().HasForeignKey(x => x.PlanVersionId).OnDelete(DeleteBehavior.Restrict);
    }
}
