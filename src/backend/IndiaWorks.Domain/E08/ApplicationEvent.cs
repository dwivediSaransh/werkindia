using System;

namespace IndiaWorks.Domain.E08;

/// <summary>
/// Immutable lifecycle event recording an action on an application (e.g. Applied, Reviewed, Shortlisted).
/// </summary>
public sealed class ApplicationEvent
{
    public Guid Id { get; private set; }
    public Guid CandidateApplicationId { get; private set; }
    public ApplicationEventType EventType { get; private set; }
    public ApplicationActorType ActorType { get; private set; }
    public Guid? ActorUserAccountId { get; private set; }
    public string? DetailsJson { get; private set; }
    public DateTime OccurredAt { get; private set; }

    // Navigation
    public CandidateApplication? Application { get; private set; }

    private ApplicationEvent() { }

    public static ApplicationEvent Create(
        Guid candidateApplicationId,
        ApplicationEventType eventType,
        ApplicationActorType actorType,
        Guid? actorUserAccountId = null,
        string? detailsJson = null,
        DateTime? occurredAt = null)
    {
        if (candidateApplicationId == Guid.Empty)
            throw new ArgumentException("CandidateApplicationId cannot be empty.", nameof(candidateApplicationId));

        return new ApplicationEvent
        {
            Id = Guid.NewGuid(),
            CandidateApplicationId = candidateApplicationId,
            EventType = eventType,
            ActorType = actorType,
            ActorUserAccountId = actorUserAccountId,
            DetailsJson = detailsJson,
            OccurredAt = occurredAt ?? DateTime.UtcNow
        };
    }
}
