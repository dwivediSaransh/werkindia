using System;

namespace IndiaWorks.Domain.E08;

/// <summary>
/// Stores candidate screening answers and requirement evaluations at application time.
/// </summary>
public sealed class ApplicationRequirementAnswer
{
    public Guid Id { get; private set; }
    public Guid CandidateApplicationId { get; private set; }
    public ApplicationRequirementType RequirementType { get; private set; }
    public string RequirementKey { get; private set; } = string.Empty;
    public string? AnswerJson { get; private set; }
    public AnswerEvaluationStatus EvaluationStatus { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Navigation
    public CandidateApplication? Application { get; private set; }

    private ApplicationRequirementAnswer() { }

    public static ApplicationRequirementAnswer Create(
        Guid candidateApplicationId,
        ApplicationRequirementType requirementType,
        string requirementKey,
        string? answerJson = null,
        AnswerEvaluationStatus evaluationStatus = AnswerEvaluationStatus.Pass,
        DateTime? createdAt = null)
    {
        if (candidateApplicationId == Guid.Empty)
            throw new ArgumentException("CandidateApplicationId cannot be empty.", nameof(candidateApplicationId));
        if (string.IsNullOrWhiteSpace(requirementKey))
            throw new ArgumentException("RequirementKey cannot be empty.", nameof(requirementKey));

        return new ApplicationRequirementAnswer
        {
            Id = Guid.NewGuid(),
            CandidateApplicationId = candidateApplicationId,
            RequirementType = requirementType,
            RequirementKey = requirementKey.Trim(),
            AnswerJson = answerJson,
            EvaluationStatus = evaluationStatus,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
    }
}
