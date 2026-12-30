using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Application.Features.E07.Implement;

public sealed record JobSearchRebuildSource(
    JobPosting Posting,
    string OrganisationName,
    bool OrganisationVerified,
    string? IndustryCode,
    string? EmployerSector,
    string? EmployeeBand,
    decimal? MinimumSalary,
    decimal? MaximumSalary,
    PayFrequency? PayFrequency);

public interface IJobSearchRebuildStore
{
    Task<RebuildJobSearchProjectionsResult> InTransactionAsync(
        Func<Task<RebuildJobSearchProjectionsResult>> rebuild, CancellationToken cancellationToken);

    Task<IReadOnlyList<JobSearchRebuildSource>> ReadPageAsync(
        DateTime? sinceUtc, DateTime throughUtc, Guid? afterId, int batchSize, CancellationToken cancellationToken);

    Task ClearAsync(CancellationToken cancellationToken);

    Task WritePageAsync(IReadOnlyList<JobSearchProjection> projections, IReadOnlyList<Guid> replaceJobIds,
        CancellationToken cancellationToken);
}
