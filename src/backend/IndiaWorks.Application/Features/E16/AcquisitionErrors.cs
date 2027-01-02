namespace IndiaWorks.Application.Features.E16;

/// <summary>Base type for acquisition intake failures with a stable machine-readable code.</summary>
public abstract class AcquisitionException : Exception
{
    protected AcquisitionException(string errorCode, string message)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public string ErrorCode { get; }
}

public sealed class AcquisitionMarketMismatchException : AcquisitionException
{
    public AcquisitionMarketMismatchException(string suppliedCountryCode, string canonicalCountryCode)
        : base(
            "ACQUISITION_MARKET_MISMATCH",
            $"Supplied market {suppliedCountryCode} conflicts with the canonical job market {canonicalCountryCode}.")
    {
        SuppliedCountryCode = suppliedCountryCode;
        CanonicalCountryCode = canonicalCountryCode;
    }

    public string SuppliedCountryCode { get; }
    public string CanonicalCountryCode { get; }
}

public sealed class AcquisitionMarketNotEnabledException : AcquisitionException
{
    public AcquisitionMarketNotEnabledException(string countryCode)
        : base("ACQUISITION_MARKET_NOT_ENABLED", $"Market {countryCode} is not enabled for acquisition intake.")
    {
        CountryCode = countryCode;
    }

    public string CountryCode { get; }
}

public sealed class AcquisitionAccessDeniedException : AcquisitionException
{
    public AcquisitionAccessDeniedException()
        : base("FORBIDDEN", "The caller is not permitted to access acquisition lead contacts.")
    {
    }
}
