namespace IndiaWorks.Domain.E08;

public enum ApplicationStatus
{
    Applied = 1,
    UnderReview = 2,
    Shortlisted = 3,
    Rejected = 4,
    Hired = 5,
    Withdrawn = 6
}

public enum ApplicationSource
{
    JobFeed = 1,
    Search = 2,
    Saved = 3,
    Alert = 4,
    Share = 5,
    Direct = 6
}
