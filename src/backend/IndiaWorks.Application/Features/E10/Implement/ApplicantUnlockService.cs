using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Application.Features.E13.Implement;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E13;

namespace IndiaWorks.Application.Features.E10.Implement;

public sealed record ApplicantUnlockAccess(
    Guid CandidateProfileId, string DisplayName, bool AlreadyUnlocked, int FreeLimit, int FreeUsed, int FreeRemaining);

public sealed class ApplicantAccessException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class ApplicantUnlockService(
    IJobApplicantsQueryRepository jobs,
    IOrganisationMembershipRepository memberships,
    ICandidateApplicationRepository applications,
    ICandidateProfileRepository profiles,
    ICandidateOrganisationBlockRepository blocks,
    IOrganisationCandidateUnlockRepository unlocks,
    IOrganisationCommercialAccessStateRepository accessStates,
    CandidateUnlockDecisionService decisions)
{
    public async Task<Guid> RequireRecruitingOrganisationAsync(Guid actorId, Guid jobPostingId, CancellationToken ct)
    {
        if (jobPostingId == Guid.Empty)
            throw new ApplicantAccessException("VALIDATION_FAILED", "A job is required.");

        var job = await jobs.GetJobPostingAsync(jobPostingId, ct);
        var membership = job is null ? null : await memberships.GetAsync(job.OrganisationId, actorId, ct);
        if (job is null || membership?.CanManageJobs() != true)
            throw new ApplicantAccessException("FORBIDDEN", "Recruiting access to this job is required.");

        return job.OrganisationId;
    }

    public async Task<ApplicantUnlockAccess> ReadAsync(Guid actorId, Guid jobPostingId, Guid candidateId, CancellationToken ct)
    {
        var (organisationId, profile) = await RequireApplicantAsync(actorId, jobPostingId, candidateId, ct);
        var unlock = await unlocks.GetByOrganisationAndCandidateAsync(organisationId, candidateId, ct);
        var state = await accessStates.GetByOrganisationIdAsync(organisationId, ct);
        var limit = state?.FreeCandidateUnlockLimit ?? OrganisationCommercialAccessState.LifetimeFreeUnlockLimit;
        var used = state?.FreeCandidateUnlockUsed ?? 0;
        var maskedName = $"Candidate {candidateId.ToString()[..8]}";
        return new ApplicantUnlockAccess(
            candidateId, unlock is null ? maskedName : profile.DisplayName ?? maskedName,
            unlock is not null, limit, used, Math.Max(0, limit - used));
    }

    public async Task<ProvisionCandidateUnlockResult> UnlockAsync(Guid actorId, Guid jobPostingId, Guid candidateId, CancellationToken ct)
    {
        var (organisationId, _) = await RequireApplicantAsync(actorId, jobPostingId, candidateId, ct);
        return await decisions.HandleAsync(new ProvisionCandidateUnlockRequest(
            organisationId, actorId, candidateId, $"unlock-{organisationId}-{candidateId}",
            InitializeLifetimeAllowance: true), ct);
    }

    private async Task<(Guid OrganisationId, CandidateProfile Profile)> RequireApplicantAsync(
        Guid actorId, Guid jobPostingId, Guid candidateId, CancellationToken ct)
    {
        if (candidateId == Guid.Empty)
            throw new ApplicantAccessException("VALIDATION_FAILED", "An applicant is required.");

        var organisationId = await RequireRecruitingOrganisationAsync(actorId, jobPostingId, ct);
        var application = await applications.GetByCandidateAndJobAsync(candidateId, jobPostingId, ct);
        if (application is null || application.Status == ApplicationStatus.Withdrawn)
            throw new ApplicantAccessException("APPLICANT_NOT_FOUND", "This applicant is no longer available for the job.");

        var profile = await profiles.GetByIdAsync(candidateId, ct);
        if (profile is null || profile.ProfileStatus != CandidateProfileStatus.Active ||
            profile.VisibilityStatus == CandidateVisibilityStatus.Hidden ||
            profile.DiscoverabilityStatus == CandidateDiscoverability.Private)
            throw new ApplicantAccessException("CANDIDATE_NOT_DISCOVERABLE", "This applicant's profile is unavailable.");

        var block = await blocks.GetByOrganisationAndCandidateAsync(organisationId, candidateId, ct);
        if (block?.Status == CandidateOrganisationBlockStatus.Active)
            throw new ApplicantAccessException("CANDIDATE_BLOCKED", "This applicant's profile is unavailable.");

        return (organisationId, profile);
    }
}
