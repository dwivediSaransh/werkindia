namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobDraftRequirementReferences
{
    Task<bool> AreActiveAsync(
        IReadOnlyList<long> skillIds,
        IReadOnlyList<long> credentialTypeIds,
        IReadOnlyList<long> assetTypeIds,
        CancellationToken cancellationToken);
}
