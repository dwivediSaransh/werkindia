namespace IndiaWorks.Domain.E13;

/// <summary>
/// Life-cycle status of a candidate/organisation block.
/// An active block prevents the organisation from accessing the candidate profile;
/// an inactive block preserves the record for audit without enforcing the boundary.
/// </summary>
public enum CandidateOrganisationBlockStatus
{
    Active,
    Inactive
}
