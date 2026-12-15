namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Request for role-template default requirements lookup.
/// </summary>
/// <param name="RoleId">Canonical role identifier.</param>
/// <param name="SpecialisationId">Optional specialisation identifier.</param>
/// <param name="WorkContextId">Optional work-context identifier.</param>
public sealed record RoleTemplateDefaultRequirementRequest(
    long RoleId,
    long? SpecialisationId = null,
    long? WorkContextId = null);
