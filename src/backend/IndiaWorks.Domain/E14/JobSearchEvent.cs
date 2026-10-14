using System.Security.Cryptography;
using System.Text;

namespace IndiaWorks.Domain.E14;

/// <summary>
/// Records an anonymized search event for candidate search/filter analytics.
/// Stores filter and query text hashes to preserve privacy without logging candidate PII.
/// </summary>
public sealed class JobSearchEvent
{
    public Guid Id { get; private set; }
    public Guid? CandidateProfileId { get; private set; }
    public Guid? SessionId { get; private set; }
    public short FilterSchemaVersion { get; private set; } = 2;
    public byte[] FilterHash { get; private set; } = default!;
    public byte[]? QueryTextHash { get; private set; }
    public Guid? GeographyId { get; private set; }
    public int? ResultCount { get; private set; }
    public string? SortCode { get; private set; }
    public string? SearchIndexVersion { get; private set; }
    public DateTime SearchedAt { get; private set; }

    private JobSearchEvent() { }

    public static JobSearchEvent Create(
        byte[] filterHash,
        short filterSchemaVersion = 2,
        byte[]? queryTextHash = null,
        Guid? candidateProfileId = null,
        Guid? sessionId = null,
        Guid? geographyId = null,
        int? resultCount = null,
        string? sortCode = null,
        string? searchIndexVersion = null,
        DateTime? searchedAt = null)
    {
        ArgumentNullException.ThrowIfNull(filterHash);
        if (filterHash.Length == 0)
            throw new ArgumentException("FilterHash cannot be empty.", nameof(filterHash));

        if (resultCount.HasValue && resultCount.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(resultCount), "ResultCount cannot be negative.");

        return new JobSearchEvent
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            SessionId = sessionId,
            FilterSchemaVersion = filterSchemaVersion,
            FilterHash = filterHash,
            QueryTextHash = queryTextHash,
            GeographyId = geographyId,
            ResultCount = resultCount,
            SortCode = sortCode?.Trim(),
            SearchIndexVersion = searchIndexVersion?.Trim(),
            SearchedAt = searchedAt ?? DateTime.UtcNow
        };
    }

    public static JobSearchEvent CreateFromFilter(
        string filterJson,
        string? queryText = null,
        short filterSchemaVersion = 2,
        Guid? candidateProfileId = null,
        Guid? sessionId = null,
        Guid? geographyId = null,
        int? resultCount = null,
        string? sortCode = null,
        string? searchIndexVersion = null,
        DateTime? searchedAt = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filterJson);

        var filterHash = SHA256.HashData(Encoding.UTF8.GetBytes(filterJson));
        var queryHash = string.IsNullOrWhiteSpace(queryText)
            ? null
            : SHA256.HashData(Encoding.UTF8.GetBytes(queryText.Trim().ToLowerInvariant()));

        return Create(
            filterHash: filterHash,
            filterSchemaVersion: filterSchemaVersion,
            queryTextHash: queryHash,
            candidateProfileId: candidateProfileId,
            sessionId: sessionId,
            geographyId: geographyId,
            resultCount: resultCount,
            sortCode: sortCode,
            searchIndexVersion: searchIndexVersion,
            searchedAt: searchedAt);
    }
}
