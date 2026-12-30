using System.Text.Json;
using IndiaWorks.Application.Features.E03.Implement;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E03;

public sealed class NationalOccupationCatalogue : INationalOccupationCatalogue
{
    private readonly string scheme;
    private readonly string version;
    private readonly NationalOccupation[] occupations;

    public NationalOccupationCatalogue()
    {
        using var document = typeof(NationalOccupationCatalogue).Assembly
            .GetManifestResourceStream("IndiaWorks.Nco2015Occupations")
            ?? throw new InvalidOperationException("The National Classification of Occupations reference data is missing.");
        var dataset = JsonSerializer.Deserialize<Dataset>(
            document, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("The National Classification of Occupations reference data is empty.");

        scheme = dataset.Scheme;
        version = dataset.Version;
        occupations = dataset.Occupations
            .Select(row => new NationalOccupation(
                row.Code, row.Title, $"{dataset.SourceByVolume[row.Volume]}#page={row.Page}", row.RoleSlug))
            .OrderBy(row => row.Code, StringComparer.Ordinal)
            .ToArray();
    }

    public NationalOccupationPage Search(string? search, int offset, int limit)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, 50);

        var term = search?.Trim();
        var matches = string.IsNullOrEmpty(term)
            ? occupations
            : occupations.Where(row => row.Code.StartsWith(term, StringComparison.Ordinal) ||
                row.Title.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
        return new NationalOccupationPage(scheme, version, matches.Length, matches.Skip(offset).Take(limit).ToArray());
    }

    private sealed record Dataset(
        string Scheme, string Version, Dictionary<string, string> SourceByVolume, OccupationRow[] Occupations);

    private sealed record OccupationRow(string Code, string Title, string Volume, int Page, string? RoleSlug);
}
