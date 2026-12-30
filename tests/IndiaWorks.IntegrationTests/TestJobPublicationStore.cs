using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.IntegrationTests;

/// <summary>Transport-fixture adapter over the same seeded aggregates. SQL lock/atomicity is covered by SQL E2E.</summary>
internal sealed class TestJobPublicationStore(IJobPostingRepository jobs, IOrganisationRepository organisations) : IJobPublicationStore
{
    private readonly Dictionary<Guid, CompensationPackage> pay = [];
    public Task<T> WithOrganisationLockAsync<T>(Guid organisationId, Func<Task<T>> action, CancellationToken ct) => action();
    public Task<JobPosting?> LoadAsync(Guid jobId, CancellationToken ct) => jobs.GetByIdAsync(jobId, ct);
    public Task<bool> IsCityAsync(Guid geographyId, CancellationToken ct) => Task.FromResult(geographyId != Guid.Empty);
    public async Task SaveTermsAsync(JobTermsRequest request, bool preserveLocations, CancellationToken ct)
    {
        var job = await jobs.GetByIdAsync(request.JobPostingId, ct) ?? throw new InvalidOperationException();
        if (!preserveLocations)
        {
            job.JobLocations.Clear();
            job.JobLocations.Add(JobLocation.Create(job.Id, geographyId: request.GeographyId, isPrimary: true));
        }
        pay[job.Id] = CompensationPackage.Create(job.Id, CurrencyCode.INR, PayFrequency.Monthly, grossMinAmount: request.MonthlySalaryMin, grossMaxAmount: request.MonthlySalaryMax);
    }
    public Task<bool> ActivateFreeEvaluationAsync(Guid organisationId, CancellationToken ct) => Task.FromResult(false);
    public async Task<(string Name, bool Verified)> OrganisationAsync(Guid id, CancellationToken ct) => ((await organisations.GetByIdAsync(id, ct))?.LegalName ?? "Synthetic employer", false);
    public async Task<decimal> ActiveJobCountAsync(Guid id, CancellationToken ct) => (await jobs.GetPublishedPostingsAsync(cancellationToken: ct)).Count(j => j.OrganisationId == id);
    public Task<CompensationPackage?> CompensationAsync(Guid jobId, CancellationToken ct) => Task.FromResult(pay.GetValueOrDefault(jobId));
    public Task<(bool IsFree, bool AnotherJobPublished, DateTime EndsAt)> FreeAllowanceAsync(Guid organisationId, Guid jobId, CancellationToken ct) => Task.FromResult((false, false, DateTime.MinValue));
    public Task SaveAsync(CancellationToken ct) => jobs.SaveChangesAsync(ct);
}
