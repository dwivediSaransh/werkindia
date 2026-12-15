using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E11;

namespace IndiaWorks.Application.Features.E11.Add;

/// <summary>
/// Repository interface for persisting and reading candidate search audit records without PII.
/// </summary>
public interface ICandidateSearchAuditRepository
{
    Task RecordAsync(CandidateSearchAudit audit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CandidateSearchAudit>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default);
}
