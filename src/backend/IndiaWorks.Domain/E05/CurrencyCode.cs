namespace IndiaWorks.Domain.E05;

/// <summary>
/// ISO 4217 currency code for compensation amounts.
/// INR is the primary supported currency; others are allowed for multi-currency employers.
/// </summary>
public enum CurrencyCode
{
    INR,
    USD,
    GBP,
    EUR,
    SGD,
    AED,
    CAD,
    AUD,
    JPY
}