using IndiaWorks.Domain.E09;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace IndiaWorks.Infrastructure.Persistence.Configurations.E09;
public sealed class EmployerApplicationNotificationConfiguration : IEntityTypeConfiguration<EmployerApplicationNotification>
{
 public void Configure(EntityTypeBuilder<EmployerApplicationNotification> b)
 {
  b.ToTable("EmployerApplicationNotifications");b.HasKey(x=>x.Id);
  b.Property(x=>x.Status).HasMaxLength(20).IsRequired();b.Property(x=>x.ErrorCode).HasMaxLength(80);
  b.Property(x=>x.ProviderMessageId).HasMaxLength(150);b.Property(x=>x.Version).IsRowVersion();
  b.HasIndex(x=>x.ApplicationId).IsUnique();b.HasIndex(x=>new{x.Status,x.NextAttemptAt});
 }
}
