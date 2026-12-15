using System.Linq.Expressions;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E06;

internal sealed class CandidateWorkPreferenceConfiguration : IEntityTypeConfiguration<CandidateWorkPreference>
{
    private const string JsonColumnType = "nvarchar(max)";

    public void Configure(EntityTypeBuilder<CandidateWorkPreference> builder)
    {
        builder.ToTable("CandidateWorkPreferences", table =>
        {
            table.HasCheckConstraint(
                "CK_CandidateWorkPreferences_ExpectedMonthlyMin",
                "[ExpectedMonthlyMin] IS NULL OR [ExpectedMonthlyMin] >= 0");
            table.HasCheckConstraint(
                "CK_CandidateWorkPreferences_ExpectedMonthlyMax",
                "[ExpectedMonthlyMax] IS NULL OR [ExpectedMonthlyMax] >= 0");
            table.HasCheckConstraint(
                "CK_CandidateWorkPreferences_ExpectedMonthlyRange",
                "[ExpectedMonthlyMin] IS NULL OR [ExpectedMonthlyMax] IS NULL OR [ExpectedMonthlyMin] <= [ExpectedMonthlyMax]");
            table.HasCheckConstraint(
                "CK_CandidateWorkPreferences_NoticePeriodDays",
                "[NoticePeriodDays] IS NULL OR ([NoticePeriodDays] >= 0 AND [NoticePeriodDays] <= 365)");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        // Multi-select preferences are persisted as JSON arrays, matching the approved
        // CandidateWorkPreference relationship intent, while the domain keeps typed collections.
        ConfigureJsonList(
            builder,
            x => x.PreferredEngagementModes,
            "PreferredEngagementModesJson",
            Serialize,
            DeserializeEngagementModes);

        ConfigureJsonList(
            builder,
            x => x.PreferredWorkModes,
            "PreferredWorkModesJson",
            Serialize,
            DeserializeWorkModes);

        ConfigureJsonList(
            builder,
            x => x.PreferredShiftTypeCodes,
            "PreferredShiftTypesJson",
            Serialize,
            DeserializeShiftTypeCodes);

        builder.Property(x => x.ExpectedMonthlyMin)
            .HasPrecision(18, 2)
            .IsRequired(false);

        builder.Property(x => x.ExpectedMonthlyMax)
            .HasPrecision(18, 2)
            .IsRequired(false);

        builder.Property(x => x.NoticePeriodDays)
            .IsRequired(false);

        builder.Property(x => x.AvailableFrom)
            .IsRequired(false);

        builder.Property(x => x.WillingToRelocate)
            .IsRequired(false);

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

        // A candidate profile owns at most one work-preference record.
        builder.HasIndex(x => x.CandidateProfileId)
            .IsUnique()
            .HasDatabaseName("UX_CandidateWorkPreferences_CandidateProfileId");

        // Supports search over candidates by relocation intent and availability.
        builder.HasIndex(x => new { x.WillingToRelocate, x.AvailableFrom })
            .HasDatabaseName("IX_CandidateWorkPreferences_Relocation_AvailableFrom");

        builder.HasIndex(x => x.NoticePeriodDays)
            .HasDatabaseName("IX_CandidateWorkPreferences_NoticePeriodDays");
    }

    private static void ConfigureJsonList<TItem>(
        EntityTypeBuilder<CandidateWorkPreference> builder,
        Expression<Func<CandidateWorkPreference, IReadOnlyList<TItem>>> property,
        string columnName,
        Func<IReadOnlyList<TItem>?, string> serialize,
        Func<string?, IReadOnlyList<TItem>> deserialize)
    {
        var converter = new ValueConverter<IReadOnlyList<TItem>, string>(
            values => serialize(values),
            json => deserialize(json));

        var comparer = new ValueComparer<IReadOnlyList<TItem>>(
            (left, right) => serialize(left) == serialize(right),
            values => serialize(values).GetHashCode(),
            values => deserialize(serialize(values)));

        var propertyBuilder = builder.Property(property)
            .HasConversion(converter)
            .HasColumnName(columnName)
            .HasColumnType(JsonColumnType)
            .IsRequired();

        propertyBuilder.Metadata.SetValueComparer(comparer);
    }

    private static string Serialize<TItem>(IReadOnlyList<TItem>? values)
    {
        return JsonSerializer.Serialize(values ?? Array.Empty<TItem>());
    }

    private static IReadOnlyList<EngagementMode> DeserializeEngagementModes(string? json) =>
        DeserializeList<EngagementMode>(json);

    private static IReadOnlyList<WorkMode> DeserializeWorkModes(string? json) =>
        DeserializeList<WorkMode>(json);

    private static IReadOnlyList<string> DeserializeShiftTypeCodes(string? json) =>
        DeserializeList<string>(json);

    private static IReadOnlyList<TItem> DeserializeList<TItem>(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return Array.Empty<TItem>();

        var values = JsonSerializer.Deserialize<List<TItem>>(json);
        return values is null ? Array.Empty<TItem>() : values;
    }
}
