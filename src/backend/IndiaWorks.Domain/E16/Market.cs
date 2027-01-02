namespace IndiaWorks.Domain.E16;

/// <summary>
/// Server-owned market contract. A market binds a canonical Geography country to the
/// currency, locale, time zone and provider eligibility used by that market. Markets are
/// disabled by default; enabling a production market is an explicit, reviewed operation.
/// </summary>
public sealed class Market
{
    public Guid Id { get; private set; }
    public Guid GeographyId { get; private set; }
    public string CountryCode { get; private set; } = default!;
    public string Currency { get; private set; } = default!;
    public string Locale { get; private set; } = default!;
    public string TimeZone { get; private set; } = default!;
    public string ProviderCode { get; private set; } = default!;
    public bool Enabled { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Market()
    {
    }

    public static Market Create(
        Guid geographyId,
        string countryCode,
        string currency,
        string locale,
        string timeZone,
        string providerCode,
        bool enabled,
        DateTime now)
    {
        if (geographyId == Guid.Empty)
            throw new ArgumentException("GeographyId must not be empty.", nameof(geographyId));

        var trimmedCountry = countryCode?.Trim();
        if (string.IsNullOrWhiteSpace(trimmedCountry))
            throw new ArgumentException("Country code is required.", nameof(countryCode));

        var country = CurrencyRules.NormaliseCountry(trimmedCountry, nameof(countryCode));
        var normalizedCurrency = CurrencyRules.NormaliseCurrency(currency, nameof(currency));
        ArgumentException.ThrowIfNullOrWhiteSpace(locale, nameof(locale));
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZone, nameof(timeZone));
        ArgumentException.ThrowIfNullOrWhiteSpace(providerCode, nameof(providerCode));

        return new Market
        {
            Id = Guid.NewGuid(),
            GeographyId = geographyId,
            CountryCode = country,
            Currency = normalizedCurrency,
            Locale = locale.Trim(),
            TimeZone = timeZone.Trim(),
            ProviderCode = providerCode.Trim().ToUpperInvariant(),
            Enabled = enabled,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void Activate(DateTime now)
    {
        Enabled = true;
        UpdatedAt = now;
    }

    public void Deactivate(DateTime now)
    {
        Enabled = false;
        UpdatedAt = now;
    }
}
