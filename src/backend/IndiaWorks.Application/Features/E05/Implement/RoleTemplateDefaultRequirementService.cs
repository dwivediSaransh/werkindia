using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Returns default requirements/questions for a role/specialisation/work-context
/// combination without persisting anything until accepted.
/// </summary>
public sealed class RoleTemplateDefaultRequirementService
{
    private readonly ILogger<RoleTemplateDefaultRequirementService> _logger;

    public RoleTemplateDefaultRequirementService(
        ILogger<RoleTemplateDefaultRequirementService> logger)
    {
        _logger = logger;
    }

    public async Task<RoleTemplateDefaultRequirementResult> ExecuteAsync(
        RoleTemplateDefaultRequirementRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate
        if (request.RoleId <= 0)
        {
            _logger.LogWarning(
                "Role-template default requirement rejected: RoleId must be positive. RoleId={RoleId}",
                request.RoleId);
            return RoleTemplateDefaultRequirementResult.Fail(
                request.RoleId,
                request.SpecialisationId,
                request.WorkContextId,
                RoleTemplateDefaultRequirementErrorCodes.ValidationFailed,
                "RoleId must be a positive integer");
        }

        // 2. Authorize/validate role existence (simplified: RoleId > 0 is valid for template lookup)
        // In a full implementation, an ITaxonomyRepository would validate the role exists.
        // For this story, we compute defaults from the provided context.

        // 3. Compute default requirements from role/specialisation/work context
        var defaults = ComputeDefaults(request);

        _logger.LogInformation(
            "Role-template default requirements computed for RoleId={RoleId} SpecialisationId={SpecialisationId} WorkContextId={WorkContextId} count={Count}",
            request.RoleId,
            request.SpecialisationId,
            request.WorkContextId,
            defaults.Count);

        // 4. Return without persisting
        await Task.CompletedTask;
        return RoleTemplateDefaultRequirementResult.Ok(
            request.RoleId,
            request.SpecialisationId,
            request.WorkContextId,
            defaults);
    }

    private static IReadOnlyList<RoleTemplateDefaultRequirementItem> ComputeDefaults(
        RoleTemplateDefaultRequirementRequest request)
    {
        var items = new List<RoleTemplateDefaultRequirementItem>();

        // Base skill requirement from the role
        items.Add(new RoleTemplateDefaultRequirementItem(
            RequirementType: "Skill",
            Value: $"Role-{request.RoleId}-core",
            Level: RequirementLevel.Required,
            Gate: ApplicationGate.None,
            Question: "Does the candidate possess the core skills for this role?"));

        // Specialisation-refined requirement
        if (request.SpecialisationId.HasValue && request.SpecialisationId.Value > 0)
        {
            items.Add(new RoleTemplateDefaultRequirementItem(
                RequirementType: "Skill",
                Value: $"Specialisation-{request.SpecialisationId.Value}-specific",
                Level: RequirementLevel.Preferred,
                Gate: ApplicationGate.Warn,
                Question: "Does the candidate have specialisation-specific skills?"));
        }

        // Work-context requirement
        if (request.WorkContextId.HasValue && request.WorkContextId.Value > 0)
        {
            items.Add(new RoleTemplateDefaultRequirementItem(
                RequirementType: "Skill",
                Value: $"WorkContext-{request.WorkContextId.Value}-context",
                Level: RequirementLevel.Required,
                Gate: ApplicationGate.Block,
                Question: "Is the candidate suitable for this work context?"));
        }

        // Language requirement (always present)
        items.Add(new RoleTemplateDefaultRequirementItem(
            RequirementType: "Language",
            Value: "EN",
            Level: RequirementLevel.Required,
            Gate: ApplicationGate.Warn,
            Question: "Does the candidate have the required language proficiency?"));

        // Experience requirement
        items.Add(new RoleTemplateDefaultRequirementItem(
            RequirementType: "Experience",
            Value: $"Role-{request.RoleId}-minimum",
            Level: RequirementLevel.Required,
            Gate: ApplicationGate.Block,
            Question: "Does the candidate meet the minimum experience requirement?"));

        return items;
    }
}
