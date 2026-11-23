using System;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Screening question for a job posting.
/// Typed question definition with required flag, options, gate and display order.
/// </summary>
public sealed class JobScreeningQuestion
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public string QuestionText { get; private set; } = default!;
    public bool IsRequired { get; private set; }
    public string? Options { get; private set; }
    public string? Gate { get; private set; }
    public int DisplayOrder { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation
    public JobPosting? JobPosting { get; private set; }

    private JobScreeningQuestion()
    {
    }

    public static JobScreeningQuestion Create(
        Guid jobPostingId,
        string questionText,
        bool isRequired = false,
        string? options = null,
        string? gate = null,
        int displayOrder = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(questionText);

        var now = DateTime.UtcNow;
        return new JobScreeningQuestion
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            QuestionText = questionText.Trim(),
            IsRequired = isRequired,
            Options = options?.Trim(),
            Gate = gate?.Trim(),
            DisplayOrder = displayOrder,
            CreatedAt = now,
            UpdatedAt = null
        };
    }

    public void Update(
        string questionText,
        bool isRequired,
        string? options,
        string? gate,
        int displayOrder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(questionText);
        QuestionText = questionText.Trim();
        IsRequired = isRequired;
        Options = options?.Trim();
        Gate = gate?.Trim();
        DisplayOrder = displayOrder;
        UpdatedAt = DateTime.UtcNow;
    }
}