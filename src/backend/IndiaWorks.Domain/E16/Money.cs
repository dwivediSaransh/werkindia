namespace IndiaWorks.Domain.E16;

/// <summary>
/// Currency-aware amount boundary. Minor units come from the currency, not from a
/// hard-coded multiplier, so zero-decimal currencies such as JPY are not multiplied
/// by 100. India remains the production provider market and keeps its existing decimal
/// checkout quote; this value object is the isolated test/projection boundary.
/// </summary>
public sealed record Money(decimal Amount, string Currency)
{
    public int MinorUnits => CurrencyRules.MinorUnits(Currency);

    public static Money Create(decimal amount, string currency)
    {
        if (amount < 0)
            throw new ArgumentException("Amount must be non-negative.", nameof(amount));

        var code = CurrencyRules.NormaliseCurrency(currency, nameof(currency));
        var minorUnits = CurrencyRules.MinorUnits(code);
        if (decimal.Round(amount, minorUnits) != amount)
            throw new ArgumentException($"Amount has more than {minorUnits} decimal places for {code}.", nameof(amount));

        return new Money(amount, code);
    }

    public long ToMinorUnits() => (long)Math.Round(Amount * CurrencyRules.PowerOfTen(MinorUnits), 0, MidpointRounding.ToEven);

    public static Money FromMinorUnits(long minorUnits, string currency)
    {
        if (minorUnits < 0)
            throw new ArgumentException("Minor units must be non-negative.", nameof(minorUnits));

        var code = CurrencyRules.NormaliseCurrency(currency, nameof(currency));
        return new Money(minorUnits / (decimal)CurrencyRules.PowerOfTen(CurrencyRules.MinorUnits(code)), code);
    }
}

public static class CurrencyRules
{
    private static readonly Dictionary<string, int> MinorUnitsByCurrency = new(StringComparer.Ordinal)
    {
        ["AED"] = 2,
        ["EUR"] = 2,
        ["GBP"] = 2,
        ["INR"] = 2,
        ["JPY"] = 0,
        ["KWD"] = 3,
        ["KRW"] = 0,
        ["SGD"] = 2,
        ["USD"] = 2,
    };

    public static int MinorUnits(string currency)
    {
        var code = NormaliseCurrency(currency, nameof(currency));
        if (!MinorUnitsByCurrency.TryGetValue(code, out var units))
            throw new ArgumentException($"Unsupported currency {code}.", nameof(currency));

        return units;
    }

    public static int PowerOfTen(int exponent) => exponent switch
    {
        0 => 1,
        2 => 100,
        3 => 1000,
        _ => throw new ArgumentOutOfRangeException(nameof(exponent), exponent, "Unsupported minor-unit exponent."),
    };

    public static string NormaliseCountry(string countryCode, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
            throw new ArgumentException("CountryCode must be supplied.", parameterName);
        if (countryCode.Length != 2 || !countryCode.All(char.IsAsciiLetter))
            throw new ArgumentException("CountryCode must be a two-letter ISO 3166-1 alpha-2 code.", parameterName);

        return countryCode.ToUpperInvariant();
    }

    public static string NormaliseCurrency(string currency, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(currency))
            throw new ArgumentException("Currency must be supplied.", parameterName);
        if (currency.Length != 3 || !currency.All(char.IsAsciiLetter))
            throw new ArgumentException("Currency must be a three-letter ISO 4217 code.", parameterName);

        return currency.ToUpperInvariant();
    }
}
