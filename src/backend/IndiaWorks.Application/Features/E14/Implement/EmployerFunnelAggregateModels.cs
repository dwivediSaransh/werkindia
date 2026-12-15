using System;

namespace IndiaWorks.Application.Features.E14.Implement;

/// <summary>
/// Input contract for the employer funnel aggregate query (IW8-255).
/// The funnel descends from jobs (the org's view of its postings) through
/// applications, unlocks, contacts, interviews, offers and hires.
/// </summary>
public sealed record EmployerFunnelAggregateQueryRequest(
    Guid OrganisationId,
    DateTime? SinceUtc = null);

/// <summary>
/// Read-only result of an employer funnel aggregate query.
/// Every field is a numeric count over existing domain entities; no candidate,
/// contact, credential or identity payload is returned.
/// </summary>
public sealed record EmployerFunnelAggregateQueryResult(
    Guid OrganisationId,
    int Jobs,
    int Applications,
    int Unlocks,
    int Contacts,
    int Interviews,
    int Offers,
    int Hires);
