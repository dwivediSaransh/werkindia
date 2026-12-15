using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Api.GraphQL.E05.Types;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Api.GraphQL.E05;

/// <summary>
/// GraphQL queries for role-template default requirements.
/// </summary>
[ExtendObjectType(OperationTypeNames.Query)]
public sealed class RoleTemplateDefaultQueries
{
    /// <summary>
    /// Returns default requirements, skills, credentials, assets, and screening suggestions
    /// for the selected taxonomy (role / specialisation / work-context).
    /// </summary>
    public async Task<RoleTemplateDefaultRequirementsPayload> RoleTemplateDefaultRequirements(
        long roleId,
        long? specialisationId,
        long? workContextId,
        [Service] RoleTemplateDefaultRequirementService service,
        CancellationToken cancellationToken)
    {
        if (roleId <= 0)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("RoleId must be a positive integer.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var request = new RoleTemplateDefaultRequirementRequest(roleId, specialisationId, workContextId);
        var result = await service.ExecuteAsync(request, cancellationToken);

        return new RoleTemplateDefaultRequirementsPayload
        {
            IsSuccess = result.IsSuccess,
            RoleId = result.RoleId,
            SpecialisationId = result.SpecialisationId,
            WorkContextId = result.WorkContextId,
            DefaultRequirements = MapDefaults(result.DefaultRequirements),
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    private static IReadOnlyList<RoleTemplateDefaultRequirementType> MapDefaults(
        IReadOnlyList<RoleTemplateDefaultRequirementItem> items)
    {
        return items.Select(item => new RoleTemplateDefaultRequirementType
        {
            RequirementType = item.RequirementType,
            Value = item.Value,
            Level = item.Level.ToString(),
            Gate = item.Gate.ToString(),
            Question = item.Question
        }).ToList().AsReadOnly();
    }
}