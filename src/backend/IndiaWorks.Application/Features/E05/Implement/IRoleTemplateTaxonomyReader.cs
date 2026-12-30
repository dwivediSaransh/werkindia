namespace IndiaWorks.Application.Features.E05.Implement;

public interface IRoleTemplateTaxonomyReader
{
    Task<RoleTemplateTaxonomyMatch?> FindActiveAsync(long roleId, long? specialisationId, long? workContextId,
        CancellationToken cancellationToken);
}

public sealed record RoleTemplateTaxonomyMatch(
    bool SpecialisationMatches,
    bool WorkContextMatches,
    IReadOnlyList<RoleTemplateDefaultRequirementItem>? ReviewedRequirements = null);
