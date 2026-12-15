using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
///A single default requirement item returned by the role-template service.
/// </summary>
/// <param name="RequirementType">Requirement category: Skill, Language, Credential, Education, Experience.</param>
/// <param name="Value">The specific requirement value (skill name, language code, etc.).</param>
/// <param name="Level">RequirementLevel for this item.</param>
/// <param name="Gate">ApplicationGate for this item.</param>
/// <param name="Question">Default question associated with this requirement.</param>
public sealed record RoleTemplateDefaultRequirementItem(
    string RequirementType,
    string Value,
    RequirementLevel Level,
    ApplicationGate Gate,
    string? Question = null);

/// <summary>
///Result of the role-template default requirements lookup.
/// </summary>
public sealed record RoleTemplateDefaultRequirementResult(
    bool IsSuccess,
    long RoleId,
    long? SpecialisationId,
    long? WorkContextId,
    IReadOnlyList<RoleTemplateDefaultRequirementItem> DefaultRequirements,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static RoleTemplateDefaultRequirementResult Ok(
        long roleId,
        long? specialisationId,
        long? workContextId,
        IReadOnlyList<RoleTemplateDefaultRequirementItem> requirements) =>
        new(true, roleId, specialisationId, workContextId, requirements);

    public static RoleTemplateDefaultRequirementResult Fail(
        long roleId,
        long? specialisationId,
        long? workContextId,
        string errorCode,
        string errorMessage) =>
        new(false, roleId, specialisationId, workContextId, [], errorCode, errorMessage);
}
