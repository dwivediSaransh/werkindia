using System;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// An asset requirement for a JobPosting. One posting can carry multiple asset requirements.
/// References the canonical AssetType taxonomy entity with RequirementLevel and ApplicationGate.
/// </summary>
public sealed class JobAssetRequirement
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    public long AssetTypeId { get; private set; }
    public AssetType AssetType { get; private set; } = default!;

    public RequirementLevel Level { get; private set; }
    public ApplicationGate ApplicationGate { get; private set; }

    private JobAssetRequirement() { }

    public static JobAssetRequirement Create(
        Guid jobPostingId,
        long assetTypeId,
        RequirementLevel level = RequirementLevel.Required,
        ApplicationGate applicationGate = ApplicationGate.Warn)
    {
        return new JobAssetRequirement
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            AssetTypeId = assetTypeId,
            Level = level,
            ApplicationGate = applicationGate
        };
    }

    public void Update(
        long assetTypeId,
        RequirementLevel level,
        ApplicationGate applicationGate)
    {
        AssetTypeId = assetTypeId;
        Level = level;
        ApplicationGate = applicationGate;
    }
}