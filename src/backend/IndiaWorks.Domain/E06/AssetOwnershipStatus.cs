namespace IndiaWorks.Domain.E06;

/// <summary>
/// How a candidate holds an asset type: outright ownership, access to it without
/// owning it, or a rental arrangement. Mirrors the approved OWNED/ACCESS/RENTAL
/// ownership intent for candidate assets.
/// </summary>
public enum AssetOwnershipStatus
{
    Owned = 1,
    Access = 2,
    Rental = 3
}
