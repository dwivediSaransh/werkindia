using IndiaWorks.Domain.E11;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E11;

internal sealed class CandidateSearchSkillBridgeConfiguration : IEntityTypeConfiguration<CandidateSearchSkillBridge>
{
    public void Configure(EntityTypeBuilder<CandidateSearchSkillBridge> builder)
    {
        builder.ToTable("CandidateSearchSkillBridges", "dbo");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.CandidateSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.SkillId)
            .IsRequired();

        builder.Property(x => x.SkillName)
            .IsRequired()
            .HasMaxLength(150);

        builder.HasOne(x => x.CandidateSearchProjection)
            .WithMany(x => x.Skills)
            .HasForeignKey(x => x.CandidateSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.SkillId)
            .HasDatabaseName("IX_CandidateSearchSkillBridges_SkillId");

        builder.HasIndex(x => new { x.SkillId, x.CandidateSearchProjectionId })
            .HasDatabaseName("IX_CandidateSearchSkillBridges_SkillId_CandidateSearchProjectionId");
    }
}

internal sealed class CandidateSearchLanguageBridgeConfiguration : IEntityTypeConfiguration<CandidateSearchLanguageBridge>
{
    public void Configure(EntityTypeBuilder<CandidateSearchLanguageBridge> builder)
    {
        builder.ToTable("CandidateSearchLanguageBridges", "dbo");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.CandidateSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.LanguageCode)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(x => x.LanguageName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Proficiency)
            .HasMaxLength(30);

        builder.HasOne(x => x.CandidateSearchProjection)
            .WithMany(x => x.Languages)
            .HasForeignKey(x => x.CandidateSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.LanguageCode)
            .HasDatabaseName("IX_CandidateSearchLanguageBridges_LanguageCode");

        builder.HasIndex(x => new { x.LanguageCode, x.CandidateSearchProjectionId })
            .HasDatabaseName("IX_CandidateSearchLanguageBridges_LanguageCode_CandidateSearchProjectionId");
    }
}

internal sealed class CandidateSearchCredentialBridgeConfiguration : IEntityTypeConfiguration<CandidateSearchCredentialBridge>
{
    public void Configure(EntityTypeBuilder<CandidateSearchCredentialBridge> builder)
    {
        builder.ToTable("CandidateSearchCredentialBridges", "dbo");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.CandidateSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.CredentialTypeId)
            .IsRequired();

        builder.Property(x => x.CredentialTypeName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.IsVerified)
            .IsRequired();

        builder.HasOne(x => x.CandidateSearchProjection)
            .WithMany(x => x.Credentials)
            .HasForeignKey(x => x.CandidateSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.CredentialTypeId)
            .HasDatabaseName("IX_CandidateSearchCredentialBridges_CredentialTypeId");

        builder.HasIndex(x => new { x.CredentialTypeId, x.CandidateSearchProjectionId })
            .HasDatabaseName("IX_CandidateSearchCredentialBridges_CredentialTypeId_CandidateSearchProjectionId");
    }
}

internal sealed class CandidateSearchGeographyBridgeConfiguration : IEntityTypeConfiguration<CandidateSearchGeographyBridge>
{
    public void Configure(EntityTypeBuilder<CandidateSearchGeographyBridge> builder)
    {
        builder.ToTable("CandidateSearchGeographyBridges", "dbo");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.CandidateSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.GeographyId)
            .IsRequired();

        builder.Property(x => x.City)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.State)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.District)
            .HasMaxLength(100);

        builder.Property(x => x.Pincode)
            .HasMaxLength(20);

        builder.Property(x => x.Latitude)
            .HasPrecision(9, 6);

        builder.Property(x => x.Longitude)
            .HasPrecision(9, 6);

        builder.HasOne(x => x.CandidateSearchProjection)
            .WithMany(x => x.Geographies)
            .HasForeignKey(x => x.CandidateSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.GeographyId)
            .HasDatabaseName("IX_CandidateSearchGeographyBridges_GeographyId");

        builder.HasIndex(x => new { x.City, x.State })
            .HasDatabaseName("IX_CandidateSearchGeographyBridges_City_State");
    }
}

internal sealed class CandidateSearchRoleBridgeConfiguration : IEntityTypeConfiguration<CandidateSearchRoleBridge>
{
    public void Configure(EntityTypeBuilder<CandidateSearchRoleBridge> builder)
    {
        builder.ToTable("CandidateSearchRoleBridges", "dbo");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.CandidateSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.RoleId)
            .IsRequired();

        builder.Property(x => x.RoleName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(x => x.SpecialisationName)
            .HasMaxLength(150);

        builder.Property(x => x.IsPrimary)
            .IsRequired();

        builder.HasOne(x => x.CandidateSearchProjection)
            .WithMany(x => x.Roles)
            .HasForeignKey(x => x.CandidateSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.RoleId)
            .HasDatabaseName("IX_CandidateSearchRoleBridges_RoleId");

        builder.HasIndex(x => x.SpecialisationId)
            .HasDatabaseName("IX_CandidateSearchRoleBridges_SpecialisationId");
    }
}

internal sealed class CandidateSearchWorkPreferenceBridgeConfiguration : IEntityTypeConfiguration<CandidateSearchWorkPreferenceBridge>
{
    public void Configure(EntityTypeBuilder<CandidateSearchWorkPreferenceBridge> builder)
    {
        builder.ToTable("CandidateSearchWorkPreferenceBridges", "dbo");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.CandidateSearchProjectionId)
            .IsRequired();

        builder.Property(x => x.WorkMode)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.EngagementMode)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.HasOne(x => x.CandidateSearchProjection)
            .WithMany(x => x.WorkPreferences)
            .HasForeignKey(x => x.CandidateSearchProjectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.WorkMode)
            .HasDatabaseName("IX_CandidateSearchWorkPreferenceBridges_WorkMode");

        builder.HasIndex(x => x.EngagementMode)
            .HasDatabaseName("IX_CandidateSearchWorkPreferenceBridges_EngagementMode");
    }
}
