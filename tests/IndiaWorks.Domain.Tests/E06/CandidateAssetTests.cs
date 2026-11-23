using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

public sealed class CandidateAssetTests
{
    [Fact]
    public void Create_WithTypeOnly_DefaultsToOwnedAndUnverified()
    {
        var profileId = Guid.NewGuid();

        var asset = CandidateAsset.Create(profileId, assetTypeId: 11);

        Assert.NotEqual(Guid.Empty, asset.Id);
        Assert.Equal(profileId, asset.CandidateProfileId);
        Assert.Equal(11, asset.AssetTypeId);
        Assert.Equal(AssetOwnershipStatus.Owned, asset.OwnershipStatus);
        Assert.True(asset.IsOwned);
        Assert.Equal(VerificationStatus.Unverified, asset.VerificationStatus);
        Assert.Null(asset.VerifiedAt);
        Assert.True(asset.CreatedAt <= DateTime.UtcNow);
        Assert.Null(asset.UpdatedAt);
    }

    [Theory]
    [InlineData(AssetOwnershipStatus.Owned)]
    [InlineData(AssetOwnershipStatus.Access)]
    [InlineData(AssetOwnershipStatus.Rental)]
    public void Create_StoresEachOwnershipStatus(AssetOwnershipStatus status)
    {
        var asset = CandidateAsset.Create(Guid.NewGuid(), assetTypeId: 3, ownershipStatus: status);

        Assert.Equal(status, asset.OwnershipStatus);
        Assert.Equal(status == AssetOwnershipStatus.Owned, asset.IsOwned);
    }

    [Fact]
    public void SetOwnershipStatus_ChangesAccessModel()
    {
        var asset = CandidateAsset.Create(Guid.NewGuid(), 3, AssetOwnershipStatus.Owned);

        asset.SetOwnershipStatus(AssetOwnershipStatus.Rental);

        Assert.Equal(AssetOwnershipStatus.Rental, asset.OwnershipStatus);
        Assert.False(asset.IsOwned);
        Assert.NotNull(asset.UpdatedAt);
    }

    [Fact]
    public void SetOwnershipStatus_WithUndefinedValue_ThrowsAndKeepsPreviousValue()
    {
        var asset = CandidateAsset.Create(Guid.NewGuid(), 3, AssetOwnershipStatus.Owned);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            asset.SetOwnershipStatus((AssetOwnershipStatus)99));

        Assert.Equal("ownershipStatus", ex.ParamName);
        Assert.Equal(AssetOwnershipStatus.Owned, asset.OwnershipStatus);
        Assert.Null(asset.UpdatedAt);
    }

    [Fact]
    public void SetVerificationStatus_ToNonVerified_ClearsVerifiedAt()
    {
        var asset = CandidateAsset.Create(
            Guid.NewGuid(), 3, verificationStatus: VerificationStatus.Verified);
        Assert.NotNull(asset.VerifiedAt);

        asset.SetVerificationStatus(VerificationStatus.Pending);

        Assert.Equal(VerificationStatus.Pending, asset.VerificationStatus);
        Assert.Null(asset.VerifiedAt);
    }

    [Fact]
    public void MarkVerified_SetsStatusAndTimestamp()
    {
        var verifiedAt = new DateTime(2026, 3, 3, 8, 0, 0, DateTimeKind.Utc);
        var asset = CandidateAsset.Create(Guid.NewGuid(), 3);

        asset.MarkVerified(verifiedAt);

        Assert.Equal(VerificationStatus.Verified, asset.VerificationStatus);
        Assert.Equal(verifiedAt, asset.VerifiedAt);
    }

    [Fact]
    public void Create_WithEmptyCandidateProfileId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateAsset.Create(Guid.Empty, assetTypeId: 1));

        Assert.Equal("candidateProfileId", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositiveAssetTypeId_ThrowsArgumentOutOfRangeException(long assetTypeId)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateAsset.Create(Guid.NewGuid(), assetTypeId));

        Assert.Equal("assetTypeId", ex.ParamName);
    }

    [Fact]
    public void Create_WithUndefinedOwnershipStatus_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateAsset.Create(Guid.NewGuid(), 1, (AssetOwnershipStatus)42));

        Assert.Equal("ownershipStatus", ex.ParamName);
    }

    [Fact]
    public void MultipleAssets_ForSameProfile_AreIndependentRecords()
    {
        var profileId = Guid.NewGuid();

        var assets = new List<CandidateAsset>
        {
            CandidateAsset.Create(profileId, 1, AssetOwnershipStatus.Owned),
            CandidateAsset.Create(profileId, 2, AssetOwnershipStatus.Access),
            CandidateAsset.Create(profileId, 3, AssetOwnershipStatus.Rental)
        };

        Assert.Equal(3, assets.Select(a => a.Id).Distinct().Count());
        Assert.All(assets, a => Assert.Equal(profileId, a.CandidateProfileId));
        Assert.Equal(
            new[] { AssetOwnershipStatus.Owned, AssetOwnershipStatus.Access, AssetOwnershipStatus.Rental },
            assets.Select(a => a.OwnershipStatus).ToArray());
    }
}
