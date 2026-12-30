using System;
using IndiaWorks.Domain.E02;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Aggregate root for a job posting within an Organisation.
/// Models title, description, engagement mode, vacancies, urgency,
/// lifecycle status, and posting/expiry dates.
/// </summary>
public sealed class JobPosting
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid? CreatedByUserAccountId { get; private set; }
    public void AssignCreator(Guid accountId) { if (CreatedByUserAccountId.HasValue) throw new InvalidOperationException("Job creator is immutable."); CreatedByUserAccountId = accountId; }
    public string Title { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public EngagementMode EngagementMode { get; private set; }
    public int? VacancyCount { get; private set; }
    public Urgency Urgency { get; private set; }
    public DraftStatus Status { get; private set; }
    public DateTime? PostedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? LastRefreshedAt { get; private set; }

    // Navigation
    public Organisation? Organisation { get; private set; }
    // Navigation collections
    public ICollection<JobPostingRole> JobPostingRole { get; private set; } = new List<JobPostingRole>();
    public ICollection<JobSkillRequirement> JobSkillRequirements { get; private set; } = new List<JobSkillRequirement>();
    public ICollection<JobLanguageRequirement> JobLanguageRequirements { get; private set; } = new List<JobLanguageRequirement>();
    public ICollection<JobCredentialRequirement> JobCredentialRequirements { get; private set; } = new List<JobCredentialRequirement>();
    public ICollection<JobAssetRequirement> JobAssetRequirements { get; private set; } = new List<JobAssetRequirement>();
    public ICollection<JobExperienceRequirement> JobExperienceRequirements { get; private set; } = new List<JobExperienceRequirement>();
    public ICollection<JobEducationRequirement> JobEducationRequirements { get; private set; } = new List<JobEducationRequirement>();
    public ICollection<JobLocation> JobLocations { get; private set; } = new List<JobLocation>();
    public ICollection<JobSchedule> JobSchedules { get; private set; } = new List<JobSchedule>();
    public ICollection<JobContactWindow> JobContactWindows { get; private set; } = new List<JobContactWindow>();
    public ICollection<JobBenefit> JobBenefits { get; private set; } = new List<JobBenefit>();
    public ICollection<JobScreeningQuestion> JobScreeningQuestions { get; private set; } = new List<JobScreeningQuestion>();
    public ICollection<JobInterviewWindow> JobInterviewWindows { get; private set; } = new List<JobInterviewWindow>();
    public ICollection<JobPublicationEvent> JobPublicationEvents { get; private set; } = new List<JobPublicationEvent>();

    public JobLocation? GetPrimaryLocation() => JobLocations
        .OrderByDescending(location => location.IsPrimary)
        .ThenBy(location => location.CreatedAt)
        .ThenBy(location => location.Id)
        .FirstOrDefault();

    private JobPosting()
    {
        JobPostingRole = new List<JobPostingRole>();
        JobSkillRequirements = new List<JobSkillRequirement>();
        JobLanguageRequirements = new List<JobLanguageRequirement>();
        JobCredentialRequirements = new List<JobCredentialRequirement>();
        JobAssetRequirements = new List<JobAssetRequirement>();
        JobExperienceRequirements = new List<JobExperienceRequirement>();
        JobEducationRequirements = new List<JobEducationRequirement>();
        JobLocations = new List<JobLocation>();
        JobSchedules = new List<JobSchedule>();
        JobContactWindows = new List<JobContactWindow>();
        JobBenefits = new List<JobBenefit>();
        JobScreeningQuestions = new List<JobScreeningQuestion>();
        JobInterviewWindows = new List<JobInterviewWindow>();
        JobPublicationEvents = new List<JobPublicationEvent>();
    }

    public static JobPosting Create(
        Guid organisationId,
        string title,
        string description,
        EngagementMode engagementMode,
        int? vacancyCount = null,
        Urgency urgency = Urgency.Normal,
        DateTime? expiresAt = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (vacancyCount.HasValue && vacancyCount.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(vacancyCount), "Vacancy count must be positive.");

        var now = DateTime.UtcNow;
        return new JobPosting
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            Title = title.Trim(),
            Description = description.Trim(),
            EngagementMode = engagementMode,
            VacancyCount = vacancyCount,
            Urgency = urgency,
            Status = DraftStatus.Draft,
            PostedAt = null,
            ExpiresAt = expiresAt,
            CreatedAt = now,
            UpdatedAt = null,
            LastRefreshedAt = null,
            JobPostingRole = new List<JobPostingRole>(),
            JobSkillRequirements = new List<JobSkillRequirement>(),
            JobLanguageRequirements = new List<JobLanguageRequirement>(),
            JobCredentialRequirements = new List<JobCredentialRequirement>(),
            JobAssetRequirements = new List<JobAssetRequirement>(),
            JobExperienceRequirements = new List<JobExperienceRequirement>(),
            JobEducationRequirements = new List<JobEducationRequirement>(),
            JobLocations = new List<JobLocation>(),
            JobSchedules = new List<JobSchedule>(),
            JobContactWindows = new List<JobContactWindow>(),
            JobBenefits = new List<JobBenefit>(),
            JobScreeningQuestions = new List<JobScreeningQuestion>(),
            JobInterviewWindows = new List<JobInterviewWindow>(),
            JobPublicationEvents = new List<JobPublicationEvent>()
        };
    }

    public void Submit()
    {
        if (Status != DraftStatus.Draft)
            throw new InvalidOperationException($"Cannot submit from {Status} state.");
        Status = DraftStatus.Submitted;
        UpdatedAt = DateTime.UtcNow;
        LastRefreshedAt = DateTime.UtcNow;
    }

    public void Publish()
    {
        if (Status != DraftStatus.Submitted && Status != DraftStatus.UnderReview)
            throw new InvalidOperationException($"Cannot publish from {Status} state.");
        Status = DraftStatus.Published;
        PostedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Close()
    {
        if (Status == DraftStatus.Closed || Status == DraftStatus.Cancelled)
            throw new InvalidOperationException($"Already {Status}.");
        Status = DraftStatus.Closed;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status == DraftStatus.Closed || Status == DraftStatus.Cancelled)
            throw new InvalidOperationException($"Already {Status}.");
        Status = DraftStatus.Cancelled;
        UpdatedAt = DateTime.UtcNow;
    }

    public void LimitAvailabilityUntil(DateTime paidThrough)
    {
        if (paidThrough == default) throw new ArgumentOutOfRangeException(nameof(paidThrough));
        if (!ExpiresAt.HasValue || ExpiresAt > paidThrough) ExpiresAt = paidThrough;
    }

    public void ExtendAvailabilityAfterPayment(DateTime paidThrough)
    {
        if (paidThrough <= DateTime.UtcNow) throw new ArgumentOutOfRangeException(nameof(paidThrough));
        if (ExpiresAt.HasValue && ExpiresAt < paidThrough) ExpiresAt = paidThrough;
    }

    public void UpdateDetails(
        string title,
        string description,
        EngagementMode engagementMode,
        int? vacancyCount,
        Urgency urgency,
        DateTime? expiresAt)
    {
        if (Status == DraftStatus.Published || Status == DraftStatus.Closed || Status == DraftStatus.Cancelled)
            throw new InvalidOperationException($"Cannot update a {Status} posting.");

        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (vacancyCount.HasValue && vacancyCount.Value <= 0)
            throw new ArgumentOutOfRangeException(nameof(vacancyCount), "Vacancy count must be positive.");

        Title = title.Trim();
        Description = description.Trim();
        EngagementMode = engagementMode;
        VacancyCount = vacancyCount;
        Urgency = urgency;
        ExpiresAt = expiresAt;
        UpdatedAt = DateTime.UtcNow;
        LastRefreshedAt = DateTime.UtcNow;
    }

    public void Pause()
    {
        if (Status != DraftStatus.Published) throw new InvalidOperationException("Only published jobs can be paused.");
        Status = DraftStatus.Paused;
        UpdatedAt = LastRefreshedAt = DateTime.UtcNow;
    }

    public void Resume()
    {
        if (Status != DraftStatus.Paused) throw new InvalidOperationException("Only paused jobs can be resumed.");
        Status = DraftStatus.Published;
        UpdatedAt = LastRefreshedAt = DateTime.UtcNow;
    }

    public void Refresh()
    {
        LastRefreshedAt = DateTime.UtcNow;
    }

    public void Fill()
    {
        LastRefreshedAt = DateTime.UtcNow;
    }

    public void Expire()
    {
        Status = DraftStatus.Expired;
        LastRefreshedAt = DateTime.UtcNow;
    }
}
