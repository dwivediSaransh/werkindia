using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using IndiaWorks.Domain.E11;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E14;

/// <summary>
/// EF Core implementation of <see cref="IEmployerFunnelAggregateRepository"/> (IW8-255).
/// Executes read-only aggregate counts over the existing normalised entities.
/// </summary>
public sealed class EfEmployerFunnelAggregateRepository : IEmployerFunnelAggregateRepository
{
    private readonly AppDbContext _context;

    public EfEmployerFunnelAggregateRepository(AppDbContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public async Task<EmployerFunnelAggregateQueryResult> GetFunnelAggregatesAsync(
        Guid organisationId,
        DateTime? sinceUtc,
        CancellationToken ct = default)
    {
        var jobs = await _context.JobPostings
            .CountAsync(p => p.OrganisationId == organisationId && WithinWindow(p.CreatedAt, sinceUtc), ct);

        var applications = await _context.CandidateApplications
            .AsNoTracking()
            .Join(_context.JobPostings, a => a.JobPostingId, j => j.Id, (a, j) => new { Application = a, JobOrganisationId = j.OrganisationId })
            .CountAsync(x => x.JobOrganisationId == organisationId && WithinWindow(x.Application.AppliedAt, sinceUtc), ct);

        var unlocks = await _context.OrganisationCandidateUnlocks
            .CountAsync(u => u.OrganisationId == organisationId && WithinWindow(u.UnlockedAt, sinceUtc), ct);

        var contacts = await _context.CandidateContactReveals
            .CountAsync(c => c.OrganisationId == organisationId && WithinWindow(c.RevealedAt, sinceUtc), ct);

        var interviews = await _context.Interviews
            .CountAsync(i => i.OrganisationId == organisationId && WithinWindow(i.CreatedAt, sinceUtc), ct);

        var offers = await _context.JobOffers
            .CountAsync(o => o.OrganisationId == organisationId && WithinWindow(o.CreatedAt, sinceUtc), ct);

        var hires = await _context.CandidateApplications
            .AsNoTracking()
            .Join(_context.JobPostings, a => a.JobPostingId, j => j.Id, (a, j) => new { Application = a, JobOrganisationId = j.OrganisationId })
            .CountAsync(x => x.JobOrganisationId == organisationId
                && x.Application.Status == ApplicationStatus.Hired
                && WithinWindow(x.Application.AppliedAt, sinceUtc), ct);

        return new EmployerFunnelAggregateQueryResult(
            OrganisationId: organisationId,
            Jobs: jobs,
            Applications: applications,
            Unlocks: unlocks,
            Contacts: contacts,
            Interviews: interviews,
            Offers: offers,
            Hires: hires);
    }

    private static bool WithinWindow(DateTime? value, DateTime? sinceUtc) =>
        !sinceUtc.HasValue || (!value.HasValue || value.Value >= sinceUtc.Value);
}
