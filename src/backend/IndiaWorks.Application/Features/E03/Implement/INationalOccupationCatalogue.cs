namespace IndiaWorks.Application.Features.E03.Implement;

public interface INationalOccupationCatalogue
{
    NationalOccupationPage Search(string? search, int offset, int limit);
}

public sealed record NationalOccupationPage(
    string Scheme,
    string Version,
    int TotalCount,
    IReadOnlyList<NationalOccupation> Items);

public sealed record NationalOccupation(string Code, string Title, string SourceUrl, string? RoleSlug);
