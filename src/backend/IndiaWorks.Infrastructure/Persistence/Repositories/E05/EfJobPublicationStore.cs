using System.Data;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobPublicationStore(AppDbContext db) : IJobPublicationStore
{
    public async Task<T> WithOrganisationLockAsync<T>(Guid organisationId, Func<Task<T>> action, CancellationToken ct)
    {
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var resource = "job-publication:" + organisationId.ToString("N");
            await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @result int; EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=15000; IF @result < 0 THROW 51000, 'Publication lock unavailable', 1;", ct);
            var result = await action();
            await tx.CommitAsync(ct);
            return result;
        });
    }

    public Task<JobPosting?> LoadAsync(Guid id, CancellationToken ct) => EfJobPostingRepository.IncludeGeographyHierarchy(db.JobPostings)
            .Include(x => x.JobPostingRole)
            .ThenInclude(x => x.Role).ThenInclude(r => r.JobFamily)
            .Include(x => x.JobPostingRole).ThenInclude(x => x.Specialisation)
            .Include(x => x.JobPostingRole).ThenInclude(x => x.WorkContext)
            .Include(x => x.JobExperienceRequirements).Include(x => x.JobEducationRequirements)
        .Include(x => x.JobSkillRequirements).Include(x => x.JobLanguageRequirements)
        .Include(x => x.JobCredentialRequirements).Include(x => x.JobAssetRequirements)
        .Include(x => x.JobBenefits).Include(x => x.JobContactWindows)
        .AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> IsCityAsync(Guid id, CancellationToken ct) => db.Geographies.AnyAsync(x => x.Id == id && x.Type == GeographyType.City, ct);
    public async Task SaveTermsAsync(JobTermsRequest request, bool preserveLocations, CancellationToken ct)
    {
        if (!preserveLocations)
        {
            var locations = await db.JobLocations.Where(x => x.JobPostingId == request.JobPostingId).ToListAsync(ct);
            if (locations is not [{ GeographyId: var city, IsPrimary: true }] || city != request.GeographyId)
            {
                db.JobLocations.RemoveRange(locations);
                db.JobLocations.Add(JobLocation.Create(request.JobPostingId, geographyId: request.GeographyId, isPrimary: true));
            }
        }
        var pay = await CompensationAsync(request.JobPostingId, ct);
        if (pay is null) db.CompensationPackages.Add(CompensationPackage.Create(request.JobPostingId, CurrencyCode.INR, PayFrequency.Monthly, grossMinAmount: request.MonthlySalaryMin, grossMaxAmount: request.MonthlySalaryMax));
        else pay.Update(CurrencyCode.INR, PayFrequency.Monthly, null, request.MonthlySalaryMin, request.MonthlySalaryMax, null);
    }
    public async Task<bool> ActivateFreeEvaluationAsync(Guid organisationId, CancellationToken ct)
    {
        if (await db.OrganisationSubscriptions.AnyAsync(x => x.OrganisationId == organisationId, ct)) return false;
        var plan = await db.SubscriptionPlans.SingleOrDefaultAsync(x => x.Code == "FREE_EVALUATION" && x.IsActive, ct);
        if (plan is null) return false;
        var version = await db.SubscriptionPlanVersions.Where(x => x.PlanId == plan.Id && x.Interval == BillingInterval.Monthly).OrderByDescending(x => x.CreatedAt).FirstOrDefaultAsync(ct);
        if (version is null || version.Amount != 0m || version.TrialDays is not > 0) return false;
        var now = DateTime.UtcNow;
        db.OrganisationSubscriptions.Add(OrganisationSubscription.Create(organisationId, version.Id, now, now.AddMonths(1)));
        return true;
    }
    public async Task<(string Name, bool Verified)> OrganisationAsync(Guid id, CancellationToken ct)
    {
        var org = await db.Organisations.SingleAsync(x => x.Id == id, ct);
        return (org.LegalName, org.VerificationStatus == Domain.E02.VerificationStatus.Verified);
    }
    public async Task<decimal> ActiveJobCountAsync(Guid id, CancellationToken ct) => await db.JobPostings.CountAsync(x => x.OrganisationId == id && x.Status == DraftStatus.Published, ct);
    public Task<CompensationPackage?> CompensationAsync(Guid id, CancellationToken ct) => db.CompensationPackages.SingleOrDefaultAsync(x => x.JobPostingId == id, ct);
    public async Task<(bool IsFree, bool AnotherJobPublished, DateTime EndsAt)> FreeAllowanceAsync(Guid organisationId, Guid jobId, CancellationToken ct)
    {
        var subscription = await db.OrganisationSubscriptions.SingleOrDefaultAsync(x => x.OrganisationId == organisationId, ct);
        if (subscription is null) return (false, false, DateTime.MinValue);
        var free = await (from version in db.SubscriptionPlanVersions join plan in db.SubscriptionPlans on version.PlanId equals plan.Id where version.Id == subscription.PlanId select plan.Code).SingleOrDefaultAsync(ct) == "FREE_EVALUATION";
        var used = free && await db.JobPostings.AnyAsync(x => x.OrganisationId == organisationId && x.Id != jobId && x.PostedAt != null, ct);
        return (free, used, subscription.CurrentPeriodEnd);
    }
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
