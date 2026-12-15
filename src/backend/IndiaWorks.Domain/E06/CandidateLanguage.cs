using System;

namespace IndiaWorks.Domain.E06;

/// <summary>
/// A language known by a candidate profile, recorded by language code with
/// independent speaking, reading and writing levels.
///
/// A candidate records a given language at most once. Levels are normalised
/// proficiency codes; a missing level means the candidate did not declare it.
/// </summary>
public sealed class CandidateLanguage
{
    private const int LanguageCodeMaxLength = 10;
    private const int LevelMaxLength = 20;

    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    public string LanguageCode { get; private set; } = default!;
    public string? SpeakingLevel { get; private set; }
    public string? ReadingLevel { get; private set; }
    public string? WritingLevel { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CandidateLanguage() { }

    public static CandidateLanguage Create(
        Guid candidateProfileId,
        string languageCode,
        string? speakingLevel = null,
        string? readingLevel = null,
        string? writingLevel = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        return new CandidateLanguage
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            LanguageCode = NormaliseLanguageCode(languageCode, nameof(languageCode)),
            SpeakingLevel = NormaliseLevel(speakingLevel, nameof(speakingLevel)),
            ReadingLevel = NormaliseLevel(readingLevel, nameof(readingLevel)),
            WritingLevel = NormaliseLevel(writingLevel, nameof(writingLevel)),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    public void SetSpeakingLevel(string? speakingLevel)
    {
        SpeakingLevel = NormaliseLevel(speakingLevel, nameof(speakingLevel));
        Touch();
    }

    public void SetReadingLevel(string? readingLevel)
    {
        ReadingLevel = NormaliseLevel(readingLevel, nameof(readingLevel));
        Touch();
    }

    public void SetWritingLevel(string? writingLevel)
    {
        WritingLevel = NormaliseLevel(writingLevel, nameof(writingLevel));
        Touch();
    }

    public void UpdateLevels(string? speakingLevel, string? readingLevel, string? writingLevel)
    {
        // Normalise and validate every level before mutating so a rejected value
        // cannot leave the record partially updated.
        var normalisedSpeaking = NormaliseLevel(speakingLevel, nameof(speakingLevel));
        var normalisedReading = NormaliseLevel(readingLevel, nameof(readingLevel));
        var normalisedWriting = NormaliseLevel(writingLevel, nameof(writingLevel));

        SpeakingLevel = normalisedSpeaking;
        ReadingLevel = normalisedReading;
        WritingLevel = normalisedWriting;
        Touch();
    }

    private static string NormaliseLanguageCode(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);

        var trimmed = value.Trim();
        if (trimmed.Length > LanguageCodeMaxLength)
            throw new ArgumentOutOfRangeException(parameterName, $"LanguageCode must be at most {LanguageCodeMaxLength} characters.");

        return trimmed.ToUpperInvariant();
    }

    private static string? NormaliseLevel(string? level, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(level))
            return null;

        var trimmed = level.Trim();
        if (trimmed.Length > LevelMaxLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Level must be at most {LevelMaxLength} characters.");

        return trimmed.ToUpperInvariant();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
