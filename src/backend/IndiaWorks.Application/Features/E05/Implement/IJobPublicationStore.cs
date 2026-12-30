using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public record JobTermsRequest(Guid JobPostingId, Guid OrganisationId, Guid CallerUserAccountId, Guid GeographyId, decimal MonthlySalaryMin, decimal MonthlySalaryMax);
public record JobTermsResult(bool IsSuccess, string? ErrorCode = null, string? ErrorMessage = null);
public interface IJobPublicationStore
{
    Task<T> WithOrganisationLockAsync<T>(Guid organisationId, Func<Task<T>> action, CancellationToken ct);
    Task<JobPosting?> LoadAsync(Guid jobId, CancellationToken ct);
    Task<bool> IsCityAsync(Guid geographyId, CancellationToken ct);
    Task SaveTermsAsync(JobTermsRequest request, bool preserveLocations, CancellationToken ct);
    Task<bool> ActivateFreeEvaluationAsync(Guid organisationId, CancellationToken ct);
    Task<(string Name, bool Verified)> OrganisationAsync(Guid organisationId, CancellationToken ct);
    Task<decimal> ActiveJobCountAsync(Guid organisationId, CancellationToken ct);
    Task<CompensationPackage?> CompensationAsync(Guid jobId, CancellationToken ct);
    Task<(bool IsFree, bool AnotherJobPublished, DateTime EndsAt)> FreeAllowanceAsync(Guid organisationId, Guid jobId, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
}
