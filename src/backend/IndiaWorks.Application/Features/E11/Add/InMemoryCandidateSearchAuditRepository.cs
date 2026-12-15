using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E11;

namespace IndiaWorks.Application.Features.E11.Add;

/// <summary>
/// In-memory implementation of ICandidateSearchAuditRepository for runtime fallback and tests.
/// </summary>
public sealed class InMemoryCandidateSearchAuditRepository : ICandidateSearchAuditRepository
{
    private readonly ConcurrentBag<CandidateSearchAudit> _audits = new();

    public Task RecordAsync(CandidateSearchAudit audit, CancellationToken cancellationToken = default)
    {
        _audits.Add(audit);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<CandidateSearchAudit>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
    {
        var matches = _audits.Where(a => a.OrganisationId == organisationId).OrderByDescending(a => a.SearchedAt).ToList();
        return Task.FromResult<IReadOnlyList<CandidateSearchAudit>>(matches);
    }
}
