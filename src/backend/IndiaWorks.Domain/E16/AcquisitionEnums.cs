namespace IndiaWorks.Domain.E16;

/// <summary>The kind of inbound record the acquisition store owns.</summary>
public enum AcquisitionLeadType
{
    CandidateInterest = 1,
    EmployerEnquiry = 2
}

/// <summary>
/// Permitted lifecycle state for an acquisition lead. Review states are explicit and are never
/// silently converted into a qualified or converted lead.
/// </summary>
public enum AcquisitionLeadState
{
    New = 1,
    Qualified = 2,
    NeedsReview = 3,
    Converted = 4,
    Unsubscribed = 5,
    Rejected = 6,
    Anonymized = 7
}

/// <summary>The approved source channel. Channel adapters share this contract.</summary>
public enum AcquisitionSource
{
    MetaClickToWhatsApp = 1,
    MetaInstantForm = 2,
    GoogleSearch = 3,
    Direct = 4,
    Other = 5
}

/// <summary>
/// Identity binding outcome. A lead is bound only through an explicit verified match supplied by
/// the approved intake flow; ambiguous or closed-job matches are retained for restricted review.
/// </summary>
public enum AcquisitionMatchStatus
{
    Unmatched = 1,
    VerifiedCandidate = 2,
    VerifiedOrganisation = 3,
    Ambiguous = 4,
    ClosedJob = 5
}

/// <summary>Consent purpose. Marketing is deliberately separate from application follow-up.</summary>
public enum AcquisitionConsentPurpose
{
    Marketing = 1,
    FollowUp = 2
}

/// <summary>Consent lifecycle. Only Granted with a valid notice version and unexpired timestamp is active.</summary>
public enum AcquisitionConsentStatus
{
    Pending = 1,
    Granted = 2,
    Withdrawn = 3,
    Expired = 4
}

/// <summary>Terminal outcome recorded on the server-owned provider receipt.</summary>
public enum AcquisitionReceiptOutcome
{
    Processed = 1,
    Duplicate = 2,
    NeedsReview = 3,
    Rejected = 4
}
