using System;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Domain.E06;

/// <summary>
/// A candidate's work preferences: the engagement modes, work modes and shift types
/// the candidate is willing to accept, plus expected monthly salary, notice period,
/// availability and relocation intent.
///
/// A candidate profile owns at most one work-preference record. Engagement modes reuse
/// the canonical E05 <see cref="EngagementMode"/> contract (GraphQL <c>EngagementType</c>)
/// and work modes reuse <see cref="WorkMode"/> (GraphQL <c>WorkMode</c>) rather than
/// introducing parallel preference concepts. Shift types stay normalised codes because the
/// canonical contract models them as strings (<c>shiftTypes: [String!]</c>).
///
/// All declared values are optional: a candidate may browse with an empty preference record.
/// </summary>
public sealed class CandidateWorkPreference
{
    private const int MaxShiftTypeCodeLength = 30;
    private const int MaxNoticePeriodDays = 365;

    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    public IReadOnlyList<EngagementMode> PreferredEngagementModes { get; private set; } = Array.Empty<EngagementMode>();
    public IReadOnlyList<WorkMode> PreferredWorkModes { get; private set; } = Array.Empty<WorkMode>();
    public IReadOnlyList<string> PreferredShiftTypeCodes { get; private set; } = Array.Empty<string>();

    public decimal? ExpectedMonthlyMin { get; private set; }
    public decimal? ExpectedMonthlyMax { get; private set; }
    public int? NoticePeriodDays { get; private set; }
    public DateOnly? AvailableFrom { get; private set; }
    public bool? WillingToRelocate { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CandidateWorkPreference() { }

    /// <summary>
    /// Creates the preference record for a candidate profile. Every preference is optional,
    /// so an empty record is a valid progressive-onboarding starting point.
    /// </summary>
    public static CandidateWorkPreference Create(
        Guid candidateProfileId,
        IEnumerable<EngagementMode>? preferredEngagementModes = null,
        IEnumerable<WorkMode>? preferredWorkModes = null,
        IEnumerable<string>? preferredShiftTypeCodes = null,
        decimal? expectedMonthlyMin = null,
        decimal? expectedMonthlyMax = null,
        int? noticePeriodDays = null,
        DateOnly? availableFrom = null,
        bool? willingToRelocate = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        return new CandidateWorkPreference
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            PreferredEngagementModes = NormaliseModes(preferredEngagementModes, nameof(preferredEngagementModes)),
            PreferredWorkModes = NormaliseModes(preferredWorkModes, nameof(preferredWorkModes)),
            PreferredShiftTypeCodes = NormaliseShiftTypeCodes(preferredShiftTypeCodes, nameof(preferredShiftTypeCodes)),
            ExpectedMonthlyMin = ValidateAmount(expectedMonthlyMin, nameof(expectedMonthlyMin)),
            ExpectedMonthlyMax = ValidateAmount(expectedMonthlyMax, nameof(expectedMonthlyMax)),
            NoticePeriodDays = ValidateNoticePeriod(noticePeriodDays, nameof(noticePeriodDays)),
            AvailableFrom = availableFrom,
            WillingToRelocate = willingToRelocate,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        }.WithValidatedRange();
    }

    /// <summary>
    /// Replaces the whole preference record in one unit of work. Every input is normalised
    /// and validated before mutation so a rejected value cannot leave a partial update.
    /// </summary>
    public void Update(
        IEnumerable<EngagementMode>? preferredEngagementModes,
        IEnumerable<WorkMode>? preferredWorkModes,
        IEnumerable<string>? preferredShiftTypeCodes,
        decimal? expectedMonthlyMin,
        decimal? expectedMonthlyMax,
        int? noticePeriodDays,
        DateOnly? availableFrom,
        bool? willingToRelocate)
    {
        var normalisedEngagementModes = NormaliseModes(preferredEngagementModes, nameof(preferredEngagementModes));
        var normalisedWorkModes = NormaliseModes(preferredWorkModes, nameof(preferredWorkModes));
        var normalisedShiftTypeCodes = NormaliseShiftTypeCodes(preferredShiftTypeCodes, nameof(preferredShiftTypeCodes));
        var validatedMin = ValidateAmount(expectedMonthlyMin, nameof(expectedMonthlyMin));
        var validatedMax = ValidateAmount(expectedMonthlyMax, nameof(expectedMonthlyMax));
        var validatedNotice = ValidateNoticePeriod(noticePeriodDays, nameof(noticePeriodDays));
        ValidateRange(validatedMin, validatedMax);

        PreferredEngagementModes = normalisedEngagementModes;
        PreferredWorkModes = normalisedWorkModes;
        PreferredShiftTypeCodes = normalisedShiftTypeCodes;
        ExpectedMonthlyMin = validatedMin;
        ExpectedMonthlyMax = validatedMax;
        NoticePeriodDays = validatedNotice;
        AvailableFrom = availableFrom;
        WillingToRelocate = willingToRelocate;
        Touch();
    }

    public void SetPreferredEngagementModes(IEnumerable<EngagementMode>? modes)
    {
        PreferredEngagementModes = NormaliseModes(modes, nameof(modes));
        Touch();
    }

    public void SetPreferredWorkModes(IEnumerable<WorkMode>? modes)
    {
        PreferredWorkModes = NormaliseModes(modes, nameof(modes));
        Touch();
    }

    public void SetPreferredShiftTypeCodes(IEnumerable<string>? shiftTypeCodes)
    {
        PreferredShiftTypeCodes = NormaliseShiftTypeCodes(shiftTypeCodes, nameof(shiftTypeCodes));
        Touch();
    }

    /// <summary>
    /// Sets the expected monthly salary range. Both bounds are optional; when both are
    /// supplied the minimum must not exceed the maximum.
    /// </summary>
    public void SetExpectedMonthlyRange(decimal? expectedMonthlyMin, decimal? expectedMonthlyMax)
    {
        var validatedMin = ValidateAmount(expectedMonthlyMin, nameof(expectedMonthlyMin));
        var validatedMax = ValidateAmount(expectedMonthlyMax, nameof(expectedMonthlyMax));
        ValidateRange(validatedMin, validatedMax);

        ExpectedMonthlyMin = validatedMin;
        ExpectedMonthlyMax = validatedMax;
        Touch();
    }

    public void SetNoticePeriodDays(int? noticePeriodDays)
    {
        NoticePeriodDays = ValidateNoticePeriod(noticePeriodDays, nameof(noticePeriodDays));
        Touch();
    }

    public void SetAvailableFrom(DateOnly? availableFrom)
    {
        AvailableFrom = availableFrom;
        Touch();
    }

    public void SetWillingToRelocate(bool? willingToRelocate)
    {
        WillingToRelocate = willingToRelocate;
        Touch();
    }

    private CandidateWorkPreference WithValidatedRange()
    {
        ValidateRange(ExpectedMonthlyMin, ExpectedMonthlyMax);
        return this;
    }

    private static IReadOnlyList<TMode> NormaliseModes<TMode>(IEnumerable<TMode>? modes, string parameterName)
        where TMode : struct, Enum
    {
        if (modes is null)
            return Array.Empty<TMode>();

        var normalised = new List<TMode>();
        foreach (var mode in modes)
        {
            if (!Enum.IsDefined(mode))
                throw new ArgumentOutOfRangeException(parameterName, $"'{mode}' is not a supported {typeof(TMode).Name} value.");

            if (!normalised.Contains(mode))
                normalised.Add(mode);
        }

        return normalised;
    }

    private static IReadOnlyList<string> NormaliseShiftTypeCodes(IEnumerable<string>? shiftTypeCodes, string parameterName)
    {
        if (shiftTypeCodes is null)
            return Array.Empty<string>();

        var normalised = new List<string>();
        foreach (var shiftTypeCode in shiftTypeCodes)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(shiftTypeCode, parameterName);

            var trimmed = shiftTypeCode.Trim();
            if (trimmed.Length > MaxShiftTypeCodeLength)
                throw new ArgumentOutOfRangeException(parameterName, $"Shift type code must be at most {MaxShiftTypeCodeLength} characters.");

            var upper = trimmed.ToUpperInvariant();
            if (!normalised.Contains(upper))
                normalised.Add(upper);
        }

        return normalised;
    }

    private static decimal? ValidateAmount(decimal? amount, string parameterName)
    {
        if (!amount.HasValue)
            return null;

        if (amount.Value < 0)
            throw new ArgumentOutOfRangeException(parameterName, "Expected monthly amount must not be negative.");

        return decimal.Round(amount.Value, 2, MidpointRounding.ToEven);
    }

    private static void ValidateRange(decimal? expectedMonthlyMin, decimal? expectedMonthlyMax)
    {
        if (expectedMonthlyMin.HasValue && expectedMonthlyMax.HasValue && expectedMonthlyMin.Value > expectedMonthlyMax.Value)
            throw new ArgumentException("Expected monthly minimum cannot exceed the expected monthly maximum.");
    }

    private static int? ValidateNoticePeriod(int? noticePeriodDays, string parameterName)
    {
        if (!noticePeriodDays.HasValue)
            return null;

        if (noticePeriodDays.Value < 0 || noticePeriodDays.Value > MaxNoticePeriodDays)
            throw new ArgumentOutOfRangeException(parameterName, $"Notice period days must be between 0 and {MaxNoticePeriodDays}.");

        return noticePeriodDays;
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
