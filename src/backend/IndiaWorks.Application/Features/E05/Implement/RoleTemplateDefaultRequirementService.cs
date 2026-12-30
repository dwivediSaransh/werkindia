namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Resolves the selected authoring taxonomy before returning an approved role template.
/// </summary>
public sealed class RoleTemplateDefaultRequirementService(IRoleTemplateTaxonomyReader taxonomy)
{
    public async Task<RoleTemplateDefaultRequirementResult> ExecuteAsync(
        RoleTemplateDefaultRequirementRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.RoleId <= 0)
            return Fail(RoleTemplateDefaultRequirementErrorCodes.ValidationFailed, "RoleId must be a positive integer");

        if (request.SpecialisationId is <= 0 || request.WorkContextId is <= 0)
            return Fail(RoleTemplateDefaultRequirementErrorCodes.ValidationFailed,
                "SpecialisationId and WorkContextId must be positive when supplied.");

        var match = await taxonomy.FindActiveAsync(request.RoleId, request.SpecialisationId, request.WorkContextId,
            cancellationToken);
        if (match is null)
            return Fail(RoleTemplateDefaultRequirementErrorCodes.RoleNotFound, "Choose an active role.");
        if (!match.SpecialisationMatches)
            return Fail(RoleTemplateDefaultRequirementErrorCodes.SpecialisationNotFound,
                "Choose an active specialisation for the selected role.");
        if (!match.WorkContextMatches)
            return Fail(RoleTemplateDefaultRequirementErrorCodes.WorkContextNotFound,
                "Choose an active work context for the selected role.");

        if (match.ReviewedRequirements is not { Count: > 0 } requirements)
            return Fail(RoleTemplateDefaultRequirementErrorCodes.TemplateNotConfigured,
                "No approved requirement template is configured for this selection.");

        return RoleTemplateDefaultRequirementResult.Ok(request.RoleId, request.SpecialisationId,
            request.WorkContextId, requirements);

        RoleTemplateDefaultRequirementResult Fail(string code, string message)
            => RoleTemplateDefaultRequirementResult.Fail(request.RoleId, request.SpecialisationId,
                request.WorkContextId, code, message);
    }
}
