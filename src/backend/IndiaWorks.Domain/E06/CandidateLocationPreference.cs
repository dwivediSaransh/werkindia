using System;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E06;

/// <summary>
/// A preferred work location for a candidate profile: a Geography node from the canonical
/// E03 hierarchy plus optional search radius, priority ordering, current-location flag and
/// relocation intent for that place.
///
/// A candidate profile owns many location preferences. The highest priority is 1 and only one
/// preference may be flagged as the candidate's current location.
/// </summary>
public sealed class CandidateLocationPreference
{
    /// <summary>Upper bound for a candidate-declared search radius, in kilometres.</summary>
    public const decimal MaxRadiusKm = 500m;

    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    public Guid GeographyId { get; private set; }
    public Geography? Geography { get; private set; }

    public decimal? RadiusKm { get; private set; }
    public int Priority { get; private set; }
    public bool IsCurrentLocation { get; private set; }
    public bool? WillingToRelocateHere { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CandidateLocationPreference() { }

    public static CandidateLocationPreference Create(
        Guid candidateProfileId,
        Guid geographyId,
        decimal? radiusKm = null,
        int priority = 1,
        bool isCurrentLocation = false,
        bool? willingToRelocateHere = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        if (geographyId == Guid.Empty)
            throw new ArgumentException("GeographyId must not be empty.", nameof(geographyId));

        return new CandidateLocationPreference
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            GeographyId = geographyId,
            RadiusKm = ValidateRadius(radiusKm, nameof(radiusKm)),
            Priority = ValidatePriority(priority, nameof(priority)),
            IsCurrentLocation = isCurrentLocation,
            WillingToRelocateHere = willingToRelocateHere,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    public void SetRadius(decimal? radiusKm)
    {
        RadiusKm = ValidateRadius(radiusKm, nameof(radiusKm));
        Touch();
    }

    public void SetPriority(int priority)
    {
        Priority = ValidatePriority(priority, nameof(priority));
        Touch();
    }

    /// <summary>
    /// Marks this preference as the candidate's current location. Because only one preference
    /// may be current, pass the candidate's other preferences so they are demoted in the same
    /// unit of work.
    /// </summary>
    public void MarkAsCurrentLocation(IEnumerable<CandidateLocationPreference>? otherPreferences = null)
    {
        if (otherPreferences is not null)
        {
            foreach (var other in otherPreferences)
            {
                if (!ReferenceEquals(other, this))
                    other.IsCurrentLocation = false;
            }
        }

        IsCurrentLocation = true;
        Touch();
    }

    public void ClearCurrentLocation()
    {
        IsCurrentLocation = false;
        Touch();
    }

    public void SetWillingToRelocateHere(bool? willingToRelocateHere)
    {
        WillingToRelocateHere = willingToRelocateHere;
        Touch();
    }

    public void Update(decimal? radiusKm, int priority, bool? willingToRelocateHere)
    {
        var validatedRadius = ValidateRadius(radiusKm, nameof(radiusKm));
        var validatedPriority = ValidatePriority(priority, nameof(priority));

        RadiusKm = validatedRadius;
        Priority = validatedPriority;
        WillingToRelocateHere = willingToRelocateHere;
        Touch();
    }

    private static decimal? ValidateRadius(decimal? radiusKm, string parameterName)
    {
        if (!radiusKm.HasValue)
            return null;

        if (radiusKm.Value < 0 || radiusKm.Value > MaxRadiusKm)
            throw new ArgumentOutOfRangeException(parameterName, $"RadiusKm must be between 0 and {MaxRadiusKm}.");

        return decimal.Round(radiusKm.Value, 2, MidpointRounding.ToEven);
    }

    private static int ValidatePriority(int priority, string parameterName)
    {
        if (priority < 1)
            throw new ArgumentOutOfRangeException(parameterName, "Priority must be at least 1, where 1 is the highest priority.");

        return priority;
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
