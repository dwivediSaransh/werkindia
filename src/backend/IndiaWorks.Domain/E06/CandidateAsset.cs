using System;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E06;

/// <summary>
/// A candidate's actual access to an asset type from the canonical E03 AssetType
/// taxonomy: whether the candidate owns it, has access to it, or rents it.
///
/// This is the candidate-side counterpart of the job-side asset requirement, not a
/// duplicate of it. A candidate records a given asset type at most once, so ownership
/// and access are expressed as the status of that single record. Verification reuses
/// the E02 verification lifecycle rather than a parallel verified flag.
/// </summary>
public sealed class CandidateAsset
{
    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    public long AssetTypeId { get; private set; }
    public AssetType? AssetType { get; private set; }

    public AssetOwnershipStatus OwnershipStatus { get; private set; }
    public VerificationStatus VerificationStatus { get; private set; }
    public DateTime? VerifiedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CandidateAsset() { }

    public static CandidateAsset Create(
        Guid candidateProfileId,
        long assetTypeId,
        AssetOwnershipStatus ownershipStatus = AssetOwnershipStatus.Owned,
        VerificationStatus verificationStatus = VerificationStatus.Unverified)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        if (assetTypeId <= 0)
            throw new ArgumentOutOfRangeException(nameof(assetTypeId), "AssetTypeId must be a positive taxonomy asset type id.");

        if (!Enum.IsDefined(ownershipStatus))
            throw new ArgumentOutOfRangeException(nameof(ownershipStatus), "OwnershipStatus must be a defined asset ownership status.");

        var now = DateTime.UtcNow;

        return new CandidateAsset
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            AssetTypeId = assetTypeId,
            OwnershipStatus = ownershipStatus,
            VerificationStatus = verificationStatus,
            VerifiedAt = verificationStatus == VerificationStatus.Verified ? now : null,
            CreatedAt = now,
            UpdatedAt = null
        };
    }

    /// <summary>
    /// True when the candidate owns the asset outright. Access and rental arrangements are
    /// recorded explicitly so product rules can distinguish them.
    /// </summary>
    public bool IsOwned => OwnershipStatus == AssetOwnershipStatus.Owned;

    public void SetOwnershipStatus(AssetOwnershipStatus ownershipStatus)
    {
        if (!Enum.IsDefined(ownershipStatus))
            throw new ArgumentOutOfRangeException(nameof(ownershipStatus), "OwnershipStatus must be a defined asset ownership status.");

        OwnershipStatus = ownershipStatus;
        Touch();
    }

    public void SetVerificationStatus(VerificationStatus status)
    {
        VerificationStatus = status;

        // VerifiedAt records when verification actually succeeded; any other status clears it.
        if (status != VerificationStatus.Verified)
            VerifiedAt = null;

        Touch();
    }

    public void MarkVerified(DateTime? verifiedAt = null)
    {
        VerificationStatus = VerificationStatus.Verified;
        VerifiedAt = verifiedAt ?? DateTime.UtcNow;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
