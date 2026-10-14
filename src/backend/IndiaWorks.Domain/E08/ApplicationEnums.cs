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

public enum ApplicationRequirementType
{
    Skill = 1,
    Credential = 2,
    Asset = 3,
    Education = 4,
    Language = 5,
    Screening = 6,
    Experience = 7
}

public enum AnswerEvaluationStatus
{
    Pass = 1,
    Warn = 2,
    Fail = 3,
    Unknown = 4
}

public enum ApplicationEventType
{
    Applied = 1,
    StatusChanged = 2,
    ScreeningSubmitted = 3,
    Withdrawn = 4,
    Reviewed = 5,
    Shortlisted = 6,
    Rejected = 7,
    Hired = 8
}

public enum ApplicationActorType
{
    Candidate = 1,
    Employer = 2,
    System = 3
}

public enum ContactChannel
{
    Call = 1,
    Whatsapp = 2,
    Chat = 3,
    Sms = 4
}
