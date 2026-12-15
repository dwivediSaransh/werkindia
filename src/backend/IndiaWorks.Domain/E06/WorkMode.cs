namespace IndiaWorks.Domain.E06;

/// <summary>
/// Preferred work mode for a candidate: how the candidate is willing to work
/// (onsite, field, remote, hybrid or home based).
/// Mirrors the canonical GraphQL <c>WorkMode</c> contract.
/// </summary>
public enum WorkMode
{
    Onsite,
    Field,
    Remote,
    Hybrid,
    HomeBased
}
