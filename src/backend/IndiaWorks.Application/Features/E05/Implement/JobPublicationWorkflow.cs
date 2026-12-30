using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Application.Features.E13.Add;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>Connects validated authoring and lifecycle transitions to the canonical search projection.</summary>
public sealed class JobPublicationWorkflow(IJobPublicationStore store, IOrganisationMembershipRepository members,
    JobLifecycleService lifecycle, JobSearchProjectorService projector, EntitlementEvaluator entitlements, IJobModerationReviewRepository moderation)
{
    private async Task<bool> CanManage(Guid organisationId, Guid caller, CancellationToken ct)
    {
        var member = await members.GetAsync(organisationId, caller, ct);
        return member is { Status: MembershipStatus.Active } && member.CanManageJobs();
    }

    public async Task<JobPublicationDetails?> DetailsAsync(Guid jobId, Guid organisationId, Guid caller, CancellationToken ct)
    {
        if (!await CanManage(organisationId, caller, ct)) return null;
        var job = await store.LoadAsync(jobId, ct);
        if (job is null || job.OrganisationId != organisationId) return null;
        var compensation = await store.CompensationAsync(jobId, ct);
        var entitlement = await entitlements.EvaluateAsync(new(organisationId, "JOB_SLOTS"), ct);
        var locations = job.JobLocations.Where(location => location.GeographyId.HasValue)
            .OrderByDescending(location => location.IsPrimary)
            .ThenBy(location => location.CreatedAt)
            .ThenBy(location => location.Id)
            .Select(location => new JobDraftLocationDetails(location.GeographyId!.Value,
                location.Geography?.Name, location.Geography?.Type, location.CandidateRadiusKm, location.IsPrimary))
            .ToArray();
        return new(PrimaryCityId(job.JobLocations.FirstOrDefault(x => x.IsPrimary)), compensation?.GrossMinAmount,
            compensation?.GrossMaxAmount, entitlement.IsSuccess, locations);
    }

    public async Task<JobTermsResult> SaveTermsAsync(JobTermsRequest request, CancellationToken ct)
    {
        if (!await CanManage(request.OrganisationId, request.CallerUserAccountId, ct))
            return new(false, "FORBIDDEN", "Active job-management membership is required.");
        return await store.WithOrganisationLockAsync(request.OrganisationId, async () =>
        {
            var job = await store.LoadAsync(request.JobPostingId, ct);
            if (job is null || job.OrganisationId != request.OrganisationId)
                return new JobTermsResult(false, "NOT_FOUND", "Job not found for this organisation.");
            if (job.Status != DraftStatus.Draft)
                return new JobTermsResult(false, "INVALID_STATE_TRANSITION", "Only draft terms can be edited.");
            if (!await store.IsCityAsync(request.GeographyId, ct) || request.MonthlySalaryMin <= 0 ||
                request.MonthlySalaryMax < request.MonthlySalaryMin || request.MonthlySalaryMax > 10000000)
                return new JobTermsResult(false, "VALIDATION_FAILED", "Choose a city and enter a positive monthly salary range.");
            var primary = job.JobLocations.FirstOrDefault(location => location.IsPrimary);
            var preserveLocations = job.JobLocations.Count > 1 || job.JobLocations.Any(location => location is
                { AddressLine1: not null } or { AddressLine2: not null } or { PostalCode: not null }
                or { Latitude: not null } or { Longitude: not null } or { CandidateRadiusKm: not null }
                or { Geography.Type: GeographyType.Locality or GeographyType.Pin });

            if (preserveLocations && PrimaryCityId(primary) != request.GeographyId)
                return new JobTermsResult(false, "LOCATION_MANAGED_IN_DRAFT", "Change the primary city in the job draft before saving terms.");

            await store.SaveTermsAsync(request, preserveLocations, ct);
            await store.SaveAsync(ct);
            return new JobTermsResult(true);
        }, ct);
    }

    private static Guid? PrimaryCityId(JobLocation? location)
    {
        var geography = location?.Geography;
        if (geography is null) return location?.GeographyId;
        if (geography.Type == GeographyType.Pin) geography = geography.Parent;
        if (geography?.Type == GeographyType.Locality) geography = geography.Parent;
        return geography?.Type == GeographyType.City ? geography.Id : null;
    }

    public async Task<JobTermsResult> ActivateFreeEvaluationAsync(Guid organisationId, Guid caller, CancellationToken ct)
    {
        if (!await CanManage(organisationId, caller, ct)) return new(false, "FORBIDDEN", "Job-management membership is required.");
        return await store.WithOrganisationLockAsync(organisationId, async () =>
        {
            var activated = await store.ActivateFreeEvaluationAsync(organisationId, ct);
            await store.SaveAsync(ct);
            return activated ? new JobTermsResult(true) : new JobTermsResult(false, "PLAN_UNAVAILABLE", "Free evaluation is unavailable or a subscription already exists.");
        }, ct);
    }

    public async Task<JobLifecycleResult> TransitionAsync(JobLifecycleRequest request, string action, CancellationToken ct)
    {
        if (!await CanManage(request.OrganisationId, request.CallerUserAccountId, ct))
            return JobLifecycleResult.Fail("FORBIDDEN", "Active job-management membership is required.");
        return await store.WithOrganisationLockAsync(request.OrganisationId, async () =>
        {
            var job = await store.LoadAsync(request.JobPostingId, ct);
            if (job is null || job.OrganisationId != request.OrganisationId)
                return JobLifecycleResult.Fail("NOT_FOUND", "Job not found for this organisation.");
            if (action is "publish" or "resume")
            {
                var review = await moderation.GetByJobPostingIdAsync(request.JobPostingId, ct);
                if (review is not null && review.Status != Domain.E13.ModerationStatus.Approved)
                    return JobLifecycleResult.Fail("MODERATION_NOT_APPROVED", "This job has not been approved by moderation.");
                var allowance = await store.FreeAllowanceAsync(request.OrganisationId, request.JobPostingId, ct);
                if (allowance.IsFree && allowance.AnotherJobPublished)
                    return JobLifecycleResult.Fail("PAYMENT_REQUIRED", "The free offer covers one job. Choose a paid plan to publish another job.");
                if (allowance.IsFree && allowance.EndsAt > DateTime.UtcNow)
                    job.LimitAvailabilityUntil(allowance.EndsAt);
                var evaluation = await entitlements.EvaluateAsync(new(request.OrganisationId, "JOB_SLOTS"), ct);
                if (!evaluation.IsSuccess || await store.ActiveJobCountAsync(request.OrganisationId, ct) >= evaluation.Limit)
                    return JobLifecycleResult.Fail("ENTITLEMENT_DENIED", "An active plan with an available job slot is required.");
            }
            var result = action switch
            {
                "publish" => await lifecycle.PublishAsync(request, ct),
                "pause" => await lifecycle.PauseAsync(request, ct),
                "resume" => await lifecycle.ResumeAsync(request, ct),
                "close" => await lifecycle.CloseAsync(request, ct),
                "fill" => await lifecycle.MarkFilledAsync(request, ct),
                _ => JobLifecycleResult.Fail("VALIDATION_FAILED", "Unknown lifecycle action.")
            };
            if (!result.IsSuccess) return result;
            var org = await store.OrganisationAsync(request.OrganisationId, ct);
            // The aggregate and projection share the transaction and commit together.
            var compensation = await store.CompensationAsync(job.Id, ct);
            var projected = await projector.ProjectJobAsync(job, org.Name, org.Verified,
                minSalary: compensation?.GrossMinAmount,
                maxSalary: compensation?.GrossMaxAmount,
                payFrequency: compensation?.PayFrequency, cancellationToken: ct);
            if (!projected.IsSuccess) throw new InvalidOperationException("Job search projection failed.");
            await store.SaveAsync(ct);
            return result;
        }, ct);
    }
}

public record JobPublicationDetails(Guid? GeographyId, decimal? MonthlySalaryMin, decimal? MonthlySalaryMax,
    bool HasActivePlan, IReadOnlyList<JobDraftLocationDetails> Locations);
public record JobDraftLocationDetails(Guid GeographyId, string? Name, GeographyType? Type, decimal? CandidateRadiusKm,
    bool IsPrimary);
