using IndiaWorks.Application.Features.E16;
using IndiaWorks.Application.Features.E16.Markets;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E16;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E16;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.E16;

public sealed class MarketExtensionTests : IClassFixture<SqlServerContainerFixture>
{
    private const string PreviousMigration = "20270102092532_AddAcquisitionLeads";
    private const string MarketsMigration = "20270102121012_AddMarkets";
    private static readonly DateTime Now = new(2027, 1, 2, 9, 30, 0, DateTimeKind.Utc);

    private readonly SqlServerContainerFixture _fixture;

    public MarketExtensionTests(SqlServerContainerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task EmptyDatabase_Applies_Markets_Migration_And_Seeds_Markets()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();

        Assert.Empty(db.Database.GetPendingMigrations());
        Assert.Contains(MarketsMigration, db.Database.GetMigrations());

        await SeedMarketAsync(db, "IN", "INR", "en-IN", "Asia/Kolkata", "RAZORPAY", true, Now);
        await SeedMarketAsync(db, "JP", "JPY", "ja-JP", "Asia/Tokyo", "FAKE", false, Now);

        var india = Assert.Single(db.Markets.AsNoTracking().Where(m => m.CountryCode == "IN"));
        var japan = Assert.Single(db.Markets.AsNoTracking().Where(m => m.CountryCode == "JP"));
        Assert.True(india.Enabled);
        Assert.False(japan.Enabled);
        Assert.Equal("INR", india.Currency);
        Assert.Equal("JPY", japan.Currency);
        Assert.Equal("Asia/Tokyo", japan.TimeZone);
    }

    [Fact]
    public async Task Upgrade_With_Existing_India_Lead_Preserves_It_And_Adds_Markets()
    {
        _fixture.ResetDatabase();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_fixture.ConnectionString)
            .Options;

        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync(PreviousMigration);

        var india = await SeedGeographyAsync(db, "IN", "India");
        var lead = AcquisitionLead.Create(
            AcquisitionLeadType.CandidateInterest,
            AcquisitionSource.MetaInstantForm,
            "upgrade-test-account",
            null,
            null,
            null,
            null,
            AcquisitionMatchStatus.Unmatched,
            null,
            null,
            null,
            null,
            null,
            null,
            "IN",
            india.Id,
            Now);
        db.AcquisitionLeads.Add(lead);
        await db.SaveChangesAsync();
        Assert.Equal(1, await db.AcquisitionLeads.CountAsync());

        await db.Database.MigrateAsync();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(1, await db.AcquisitionLeads.CountAsync());
        Assert.Equal(0, await db.Markets.CountAsync());

        var japan = await SeedGeographyAsync(db, "JP", "Japan");
        await SeedLeadAsync(db, japan.Id, "JP", "jp@example.com");
        Assert.Equal(2, await db.AcquisitionLeads.CountAsync());
        Assert.Equal(1, await db.AcquisitionLeads.CountAsync(l => l.CountryCode == "IN"));
    }

    [Fact]
    public async Task Japan_Fixture_Is_Isolated_And_Grouped_Reporting_Counts_By_Market_Currency()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();

        var india = await SeedMarketAsync(db, "IN", "INR", "en-IN", "Asia/Kolkata", "RAZORPAY", true, Now);
        var japan = await SeedMarketAsync(db, "JP", "JPY", "ja-JP", "Asia/Tokyo", "FAKE", true, Now);

        await SeedLeadAsync(db, india.GeographyId, "IN", "in@example.com");
        await SeedLeadAsync(db, japan.GeographyId, "JP", "jp@example.com");

        var report = await new EfAcquisitionLeadRepository(db).CountLeadsByMarketAsync(CancellationToken.None);
        var indiaRow = Assert.Single(report, r => r.CountryCode == "IN");
        var japanRow = Assert.Single(report, r => r.CountryCode == "JP");

        Assert.Equal("INR", indiaRow.Currency);
        Assert.True(indiaRow.MarketEnabled);
        Assert.Equal(1, indiaRow.LeadCount);
        Assert.Equal("JPY", japanRow.Currency);
        Assert.True(japanRow.MarketEnabled);
        Assert.Equal(1, japanRow.LeadCount);
        Assert.Equal(2, await db.AcquisitionLeads.CountAsync());
    }

    [Fact]
    public async Task Disabled_Japan_Market_Fails_Closed_Without_Returning_It()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();

        await SeedMarketAsync(db, "IN", "INR", "en-IN", "Asia/Kolkata", "RAZORPAY", true, Now);
        await SeedMarketAsync(db, "JP", "JPY", "ja-JP", "Asia/Tokyo", "FAKE", false, Now);

        var catalog = new EfMarketCatalog(db);
        Assert.Null(await catalog.FindEnabledAsync("JP", CancellationToken.None));
        Assert.NotNull(await catalog.FindEnabledAsync("IN", CancellationToken.None));
    }

    [Fact]
    public async Task Japan_Market_Keeps_ZeroMinorUnits_And_Rejects_SubUnitPrecision()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();

        var japan = await SeedMarketAsync(db, "JP", "JPY", "ja-JP", "Asia/Tokyo", "FAKE", false, Now);
        Assert.Equal("JPY", japan.Currency);
        Assert.Equal(0, new Money(1000m, "JPY").MinorUnits);
        Assert.Throws<ArgumentException>(() => Money.Create(1000.50m, "JPY"));
    }

    [Fact]
    public async Task Disabled_Japan_Market_With_India_Provider_Default_Fails_Closed_Without_Fallback()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();

        await SeedMarketAsync(db, "IN", "INR", "en-IN", "Asia/Kolkata", "RAZORPAY", true, Now);
        await SeedMarketAsync(db, "JP", "JPY", "ja-JP", "Asia/Tokyo", "RAZORPAY", false, Now);

        var catalog = new EfMarketCatalog(db);
        var india = await catalog.FindEnabledAsync("IN", CancellationToken.None);
        Assert.NotNull(india);
        Assert.Equal("RAZORPAY", india!.ProviderCode);
        Assert.Null(await catalog.FindEnabledAsync("JP", CancellationToken.None));

        var disabledJapan = Assert.Single(db.Markets.AsNoTracking().Where(m => m.CountryCode == "JP"));
        Assert.False(disabledJapan.Enabled);
        Assert.Equal("RAZORPAY", disabledJapan.ProviderCode);

        var ex = await Assert.ThrowsAsync<MarketQuoteException>(() =>
            new MarketQuoteService(catalog).QuoteAsync(
                new MarketQuoteRequest(disabledJapan.Id, 1000m, "JPY"), Now, CancellationToken.None));
        Assert.Equal("MARKET_NOT_ENABLED", ex.ErrorCode);
    }

    [Fact]
    public async Task Japan_Lead_With_State_Geography_Reports_Under_Country_Market()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();

        await SeedMarketAsync(db, "IN", "INR", "en-IN", "Asia/Kolkata", "RAZORPAY", true, Now);
        await SeedMarketAsync(db, "JP", "JPY", "ja-JP", "Asia/Tokyo", "FAKE", true, Now);

        var japanCountry = await db.Geographies.AsNoTracking().SingleAsync(
            g => g.Code == "JP" && g.Type == GeographyType.Country);
        var tokyo = Geography.Create(GeographyType.City, "Tokyo", "JP-13-TYO", japanCountry.Id);
        db.Geographies.Add(tokyo);
        await db.SaveChangesAsync();

        await SeedLeadAsync(db, tokyo.Id, "JP", "tokyo@example.com");

        var report = await new EfAcquisitionLeadRepository(db).CountLeadsByMarketAsync(CancellationToken.None);
        var japanRow = Assert.Single(report, r => r.CountryCode == "JP");
        Assert.Equal("JPY", japanRow.Currency);
        Assert.True(japanRow.MarketEnabled);
        Assert.Equal(1, japanRow.LeadCount);
        Assert.Equal(0, await db.AcquisitionLeads.CountAsync(l => l.CountryCode == "IN"));
    }

    private async Task<AppDbContext> CreateDatabaseAsync()
    {
        _fixture.ResetDatabase();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_fixture.ConnectionString)
            .Options;
        var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
        return db;
    }

    private static async Task<Geography> SeedGeographyAsync(AppDbContext db, string countryCode, string name)
    {
        var existing = await db.Geographies
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Code == countryCode && g.Type == GeographyType.Country);
        if (existing is not null)
            return existing;

        var country = Geography.Create(GeographyType.Country, name, countryCode);
        db.Geographies.Add(country);
        await db.SaveChangesAsync();
        return country;
    }

    private static async Task<Market> SeedMarketAsync(
        AppDbContext db,
        string countryCode,
        string currency,
        string locale,
        string timeZone,
        string providerCode,
        bool enabled,
        DateTime now)
    {
        var country = await SeedGeographyAsync(db, countryCode, countryCode == "IN" ? "India" : "Japan");
        var market = Market.Create(country.Id, countryCode, currency, locale, timeZone, providerCode, enabled, now);
        db.Markets.Add(market);
        await db.SaveChangesAsync();
        return market;
    }

    private static async Task SeedLeadAsync(AppDbContext db, Guid geographyId, string countryCode, string email)
    {
        var lead = AcquisitionLead.Create(
            AcquisitionLeadType.CandidateInterest,
            AcquisitionSource.MetaInstantForm,
            "report-test-account",
            null,
            null,
            null,
            null,
            AcquisitionMatchStatus.Unmatched,
            null,
            null,
            null,
            null,
            null,
            null,
            countryCode,
            geographyId,
            Now);
        db.AcquisitionLeads.Add(lead);
        await db.SaveChangesAsync();
    }
}
