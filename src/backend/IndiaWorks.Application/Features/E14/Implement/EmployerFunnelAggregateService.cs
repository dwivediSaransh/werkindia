using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E14.Implement;

/// <summary>
/// Implements the employer funnel aggregate query (IW8-255).
/// Executes a read-only funnel over existing domain entities:
/// jobs -> applications -> unlocks -> contacts -> interviews -> offers -> hires.
/// No candidate, contact, credential or identity payload is exposed or logged.
/// </summary>
public sealed class EmployerFunnelAggregateService
{
    private readonly IEmployerFunnelAggregateRepository _repository;
    private readonly ILogger<EmployerFunnelAggregateService> _logger;

    public EmployerFunnelAggregateService(
        IEmployerFunnelAggregateRepository repository,
        ILogger<EmployerFunnelAggregateService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<EmployerFunnelAggregateQueryResult> ExecuteQueryAsync(
        EmployerFunnelAggregateQueryRequest request,
        CancellationToken ct = default)
    {
        if (request.OrganisationId == Guid.Empty)
        {
            throw new ArgumentException("OrganisationId must not be empty.", nameof(request));
        }

        _logger.LogInformation(
            "Executing employer funnel aggregate query for organisation {OrganisationId}",
            MaskGuid(request.OrganisationId));

        var result = await _repository.GetFunnelAggregatesAsync(
            request.OrganisationId, request.SinceUtc, ct);

        return result;
    }

    private static string MaskGuid(Guid guid) => guid.ToString("N")[..8];
}
