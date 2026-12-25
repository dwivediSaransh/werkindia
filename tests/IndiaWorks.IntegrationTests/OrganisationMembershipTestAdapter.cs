using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Domain.E02;

namespace IndiaWorks.IntegrationTests;

/// <summary>Adapts the explicit membership state held by existing organisation fakes.</summary>
internal sealed class OrganisationMembershipTestAdapter(IOrganisationRepository organisations) : IOrganisationMembershipRepository
{
    public async Task<OrganisationMembership?> GetAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
        => await organisations.IsUserOrganisationMemberAsync(organisationId, userAccountId, cancellationToken)
            ? OrganisationMembership.Create(organisationId, userAccountId, OrganisationRole.Recruiter) : null;
    public Task AddAsync(OrganisationMembership membership, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<OrganisationMembership>>([]);
    public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<OrganisationMembership>>([]);
    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
