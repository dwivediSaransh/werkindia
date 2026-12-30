namespace IndiaWorks.Application.Features.E05.Implement;

public sealed record DraftJobLocationInput(Guid GeographyId, decimal? CandidateRadiusKm = null);

internal static class DraftJobLocationValidation
{
    private const int MaxDraftLocations = 20;
    private const decimal MaxRadiusKm = 999_999.99m;

    public static async Task<string?> GetErrorAsync(
        IReadOnlyList<DraftJobLocationInput> locations,
        IJobDraftLocationStore store,
        CancellationToken cancellationToken)
    {
        if (locations.Count > MaxDraftLocations)
            return "Choose up to 20 locations.";

        var geographyIds = locations.Select(location => location.GeographyId).ToArray();
        if (geographyIds.Contains(Guid.Empty) || geographyIds.Distinct().Count() != geographyIds.Length ||
            locations.Any(location => location.CandidateRadiusKm is { } radius &&
                (radius <= 0 || radius > MaxRadiusKm || decimal.Round(radius, 2) != radius)))
        {
            return "Choose up to 20 distinct locations and use positive radii with at most two decimal places.";
        }

        if (geographyIds.Length != 0 && !await store.AreAuthoringGeographiesAsync(geographyIds, cancellationToken))
            return "Choose a known city, locality or postal code for each location.";

        return null;
    }
}
