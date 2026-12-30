using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E03;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfRoleTemplateTaxonomyReader(AppDbContext context) : IRoleTemplateTaxonomyReader
{
    public Task<RoleTemplateTaxonomyMatch?> FindActiveAsync(long roleId, long? specialisationId, long? workContextId,
        CancellationToken cancellationToken)
        => context.Roles.AsNoTracking()
            .Where(role => role.Id == roleId && role.IsActive && role.TaxonomyVersion!.Status == TaxonomyVersionStatus.Active)
            .Select(role => new RoleTemplateTaxonomyMatch(
                specialisationId == null || context.Specialisations.Any(specialisation =>
                    specialisation.Id == specialisationId && specialisation.RoleId == role.Id && specialisation.IsActive),
                workContextId == null || context.WorkContexts.Any(workContext =>
                    workContext.Id == workContextId && workContext.RoleId == role.Id && workContext.IsActive)))
            .SingleOrDefaultAsync(cancellationToken);
}
