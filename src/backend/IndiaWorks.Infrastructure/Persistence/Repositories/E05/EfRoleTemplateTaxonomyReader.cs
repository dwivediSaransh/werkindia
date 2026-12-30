using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E03;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfRoleTemplateTaxonomyReader(AppDbContext context, ReviewedRoleTemplateCatalog catalogue)
    : IRoleTemplateTaxonomyReader
{
    public async Task<RoleTemplateTaxonomyMatch?> FindActiveAsync(long roleId, long? specialisationId, long? workContextId,
        CancellationToken cancellationToken)
    {
        var selection = await context.Roles.AsNoTracking()
            .Where(role => role.Id == roleId && role.IsActive && role.TaxonomyVersion!.Status == TaxonomyVersionStatus.Active)
            .Select(role => new
            {
                role.Slug,
                role.TaxonomyVersion!.SemanticVersion,
                SpecialisationCode = context.Specialisations
                    .Where(specialisation => specialisation.Id == specialisationId &&
                        specialisation.RoleId == role.Id && specialisation.IsActive)
                    .Select(specialisation => specialisation.Code).SingleOrDefault(),
                WorkContextCode = context.WorkContexts
                    .Where(workContext => workContext.Id == workContextId &&
                        workContext.RoleId == role.Id && workContext.IsActive)
                    .Select(workContext => workContext.Code).SingleOrDefault()
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (selection is null)
            return null;

        var specialisationMatches = specialisationId is null || selection.SpecialisationCode is not null;
        var workContextMatches = workContextId is null || selection.WorkContextCode is not null;
        var requirements = specialisationMatches && workContextMatches
            ? catalogue.Find(selection.SemanticVersion, selection.Slug, selection.SpecialisationCode, selection.WorkContextCode)
            : null;

        return new RoleTemplateTaxonomyMatch(specialisationMatches, workContextMatches, requirements);
    }
}
