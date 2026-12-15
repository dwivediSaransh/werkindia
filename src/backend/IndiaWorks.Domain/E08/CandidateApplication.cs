using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E08;

/// <summary>
/// Represents a job application submitted by a candidate.
/// Invariant: Unique application per (CandidateProfileId, JobPostingId).
/// Tracks status progression, source channel, snapshot, answers, and audit lifecycle events.
/// </summary>
public sealed class CandidateApplication
{
    private readonly List<ApplicationRequirementAnswer> _requirementAnswers = new();
    private readonly List<ApplicationEvent> _events = new();

    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public Guid JobPostingId { get; private set; }
    public ApplicationStatus Status { get; private set; }
    public ApplicationSource Source { get; private set; }
    public DateTime AppliedAt { get; private set; }
    public DateTime LastStatusAt { get; private set; }
    public DateTime? WithdrawnAt { get; private set; }
    public long? CandidateProfileVersion { get; private set; }
    public byte[]? JobPostingVersion { get; private set; }

    // Navigations
    public CandidateProfile? CandidateProfile { get; private set; }
    public JobPosting? JobPosting { get; private set; }
    public ApplicationSnapshot? Snapshot { get; private set; }
    public IReadOnlyCollection<ApplicationRequirementAnswer> RequirementAnswers => _requirementAnswers.AsReadOnly();
    public IReadOnlyCollection<ApplicationEvent> Events => _events.AsReadOnly();

    private CandidateApplication() { }

    public static CandidateApplication Create(
        Guid candidateProfileId,
        Guid jobPostingId,
        ApplicationSource source = ApplicationSource.JobFeed,
        long? profileVersion = null,
        byte[]? jobVersion = null,
        DateTime? appliedAt = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId cannot be empty.", nameof(candidateProfileId));
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("JobPostingId cannot be empty.", nameof(jobPostingId));

        var now = appliedAt ?? DateTime.UtcNow;

        var app = new CandidateApplication
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            JobPostingId = jobPostingId,
            Status = ApplicationStatus.Applied,
            Source = source,
            AppliedAt = now,
            LastStatusAt = now,
            CandidateProfileVersion = profileVersion,
            JobPostingVersion = jobVersion
        };

        // Automatically record initial Applied event
        app._events.Add(ApplicationEvent.Create(
            app.Id,
            ApplicationEventType.Applied,
            ApplicationActorType.Candidate,
            occurredAt: now));

        return app;
    }

    public void SetSnapshot(string candidateSnapshotJson, string jobSnapshotJson, DateTime? createdAt = null)
    {
        Snapshot = ApplicationSnapshot.Create(Id, candidateSnapshotJson, jobSnapshotJson, createdAt);
    }

    public void AddRequirementAnswer(
        ApplicationRequirementType requirementType,
        string requirementKey,
        string? answerJson = null,
        AnswerEvaluationStatus evaluationStatus = AnswerEvaluationStatus.Pass,
        DateTime? createdAt = null)
    {
        var answer = ApplicationRequirementAnswer.Create(
            Id,
            requirementType,
            requirementKey,
            answerJson,
            evaluationStatus,
            createdAt);

        _requirementAnswers.Add(answer);
    }

    public void AddEvent(
        ApplicationEventType eventType,
        ApplicationActorType actorType,
        Guid? actorUserAccountId = null,
        string? detailsJson = null,
        DateTime? occurredAt = null)
    {
        var evt = ApplicationEvent.Create(
            Id,
            eventType,
            actorType,
            actorUserAccountId,
            detailsJson,
            occurredAt);

        _events.Add(evt);
    }

    public void UpdateStatus(ApplicationStatus newStatus, DateTime? statusAt = null)
    {
        UpdateStatus(newStatus, ApplicationActorType.System, null, statusAt);
    }

    public void UpdateStatus(
        ApplicationStatus newStatus,
        ApplicationActorType actorType,
        Guid? actorUserAccountId = null,
        DateTime? statusAt = null)
    {
        Status = newStatus;
        LastStatusAt = statusAt ?? DateTime.UtcNow;

        if (newStatus == ApplicationStatus.Withdrawn)
        {
            WithdrawnAt = LastStatusAt;
        }

        var eventType = newStatus switch
        {
            ApplicationStatus.UnderReview => ApplicationEventType.Reviewed,
            ApplicationStatus.Shortlisted => ApplicationEventType.Shortlisted,
            ApplicationStatus.Rejected => ApplicationEventType.Rejected,
            ApplicationStatus.Hired => ApplicationEventType.Hired,
            ApplicationStatus.Withdrawn => ApplicationEventType.Withdrawn,
            _ => ApplicationEventType.StatusChanged
        };

        AddEvent(eventType, actorType, actorUserAccountId, occurredAt: LastStatusAt);
    }

    public void Withdraw(DateTime? withdrawnAt = null)
    {
        Withdraw(ApplicationActorType.Candidate, null, withdrawnAt);
    }

    public void Withdraw(ApplicationActorType actorType, Guid? actorUserAccountId = null, DateTime? withdrawnAt = null)
    {
        UpdateStatus(ApplicationStatus.Withdrawn, actorType, actorUserAccountId, withdrawnAt);
    }
}
