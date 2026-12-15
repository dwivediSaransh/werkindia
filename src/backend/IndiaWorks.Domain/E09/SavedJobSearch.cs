namespace IndiaWorks.Domain.E09;

using System;
using IndiaWorks.Domain.E06;

/// <summary>
/// Persists candidate's saved job search criteria (JobSearchInput JSON), schema version,
/// sort code, and default search flag for search reuse and job alert evaluation.
/// </summary>
public sealed class SavedJobSearch
{
    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public string? Name { get; private set; }
    public short FilterSchemaVersion { get; private set; }
    public string FilterJson { get; private set; } = null!;
    public string? SortCode { get; private set; }
    public bool IsDefault { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Navigation
    public CandidateProfile? CandidateProfile { get; private set; }

    private SavedJobSearch() { }

    public static SavedJobSearch Create(
        Guid candidateProfileId,
        string filterJson,
        string? name = null,
        string? sortCode = null,
        bool isDefault = false,
        short filterSchemaVersion = 2,
        DateTime? createdAt = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId cannot be empty.", nameof(candidateProfileId));
        if (string.IsNullOrWhiteSpace(filterJson))
            throw new ArgumentException("FilterJson cannot be empty.", nameof(filterJson));

        var now = createdAt ?? DateTime.UtcNow;
        return new SavedJobSearch
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            FilterJson = filterJson,
            Name = name,
            SortCode = sortCode,
            IsDefault = isDefault,
            FilterSchemaVersion = filterSchemaVersion,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public void Update(string filterJson, string? name, string? sortCode, bool isDefault, short filterSchemaVersion = 2)
    {
        if (string.IsNullOrWhiteSpace(filterJson))
            throw new ArgumentException("FilterJson cannot be empty.", nameof(filterJson));

        FilterJson = filterJson;
        Name = name;
        SortCode = sortCode;
        IsDefault = isDefault;
        FilterSchemaVersion = filterSchemaVersion;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SetDefault(bool isDefault)
    {
        IsDefault = isDefault;
        UpdatedAt = DateTime.UtcNow;
    }
}
