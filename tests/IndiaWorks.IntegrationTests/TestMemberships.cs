using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Domain.E02;

namespace IndiaWorks.IntegrationTests;

internal sealed class TestMemberships : IOrganisationMembershipRepository
{
    private readonly List<OrganisationMembership> entries = [];
    public void Allow(Guid organisation, Guid user, OrganisationRole role = OrganisationRole.Recruiter)
        => entries.Add(OrganisationMembership.Create(organisation, user, role));
    public Task AddAsync(OrganisationMembership membership, CancellationToken cancellationToken = default) { entries.Add(membership); return Task.CompletedTask; }
    public Task<OrganisationMembership?> GetAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
        => Task.FromResult(entries.LastOrDefault(m => m.OrganisationId == organisationId && m.UserAccountId == userAccountId));
    public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<OrganisationMembership>>(entries.Where(m => m.UserAccountId == id).ToList());
    public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<OrganisationMembership>>(entries.Where(m => m.OrganisationId == id).ToList());
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
