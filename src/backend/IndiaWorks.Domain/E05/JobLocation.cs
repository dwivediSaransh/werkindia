using System;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Structured location for a JobPosting. References a Geography node
/// (country/state/district/city) plus optional free-form address details.
/// </summary>
public sealed class JobLocation
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    public Guid? GeographyId { get; private set; }
    public Geography? Geography { get; private set; }

    public string? AddressLine1 { get; private set; }
    public string? AddressLine2 { get; private set; }
    public string? PostalCode { get; private set; }

    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }
    public decimal? CandidateRadiusKm { get; private set; }

    public bool IsPrimary { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private JobLocation() { }

    public static JobLocation Create(
        Guid jobPostingId,
        Guid? geographyId = null,
        string? addressLine1 = null,
        string? addressLine2 = null,
        string? postalCode = null,
        decimal? latitude = null,
        decimal? longitude = null,
        decimal? candidateRadiusKm = null,
        bool isPrimary = false)
    {
        return new JobLocation
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            GeographyId = geographyId,
            AddressLine1 = string.IsNullOrWhiteSpace(addressLine1) ? null : addressLine1.Trim(),
            AddressLine2 = string.IsNullOrWhiteSpace(addressLine2) ? null : addressLine2.Trim(),
            PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim(),
            Latitude = latitude,
            Longitude = longitude,
            CandidateRadiusKm = candidateRadiusKm,
            IsPrimary = isPrimary,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void SetPrimary(bool primary)
    {
        IsPrimary = primary;
    }

    public void SetCandidateRadius(decimal? radiusKm)
    {
        CandidateRadiusKm = radiusKm;
    }

    public IEnumerable<Geography> GetGeographyHierarchy()
    {
        for (var geography = Geography; geography is not null; geography = geography.Parent)
        {
            yield return geography;
            if (geography.Parent is not { } parent || parent.Type >= geography.Type)
                yield break;
        }
    }
}
