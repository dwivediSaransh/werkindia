using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.IntegrationTests;

internal sealed class TestJobProjectionStore : IJobSearchProjectionRepository
{
    private readonly Dictionary<Guid, JobSearchProjection> values = [];
    public Task<JobSearchProjection?> GetByJobPostingIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(values.GetValueOrDefault(id));
    public Task<JobSearchProjection?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(values.Values.FirstOrDefault(p => p.Id == id));
    public Task UpsertAsync(JobSearchProjection value, CancellationToken ct = default) { values[value.JobPostingId] = value; return Task.CompletedTask; }
    public Task DeleteByJobPostingIdAsync(Guid id, CancellationToken ct = default) { values.Remove(id); return Task.CompletedTask; }
    public Task<IReadOnlyList<JobSearchProjection>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JobSearchProjection>>(values.Values.ToList());
    public Task TruncateAllAsync(CancellationToken ct = default) { values.Clear(); return Task.CompletedTask; }
    public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
}
