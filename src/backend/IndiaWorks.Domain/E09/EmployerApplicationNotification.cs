using IndiaWorks.Domain.E02;

namespace IndiaWorks.Domain.E09;

/// <summary>Durable transactional alert. Contains account references, never recipient contact data.</summary>
public sealed class EmployerApplicationNotification
{
    public Guid Id { get; private set; }
    public Guid ApplicationId { get; private set; }
    public Guid JobPostingId { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid? RecipientAccountId { get; private set; }
    public string Status { get; private set; } = "Queued";
    public int Attempts { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public DateTime? LeaseUntil { get; private set; }
    public DateTime? AcceptedAt { get; private set; }
    public string? ProviderMessageId { get; private set; }
    public string? ErrorCode { get; private set; }
    public byte[] Version { get; private set; } = [];
    private EmployerApplicationNotification() { }

    public static EmployerApplicationNotification Create(Guid applicationId, Guid jobId, Guid orgId, Guid? creator, IReadOnlyList<OrganisationMembership> memberships)
    {
        var active = memberships.Where(x => x.Status == MembershipStatus.Active && x.CanManageJobs()).ToList();
        var recipient = active.FirstOrDefault(x => x.UserAccountId == creator)
            ?? active.Where(x => x.Role is OrganisationRole.Owner or OrganisationRole.Admin)
                .OrderBy(x => x.Role == OrganisationRole.Owner ? 0 : 1).ThenBy(x => x.CreatedAt).ThenBy(x => x.UserAccountId).FirstOrDefault();
        var now = DateTime.UtcNow;
        return new() { Id=Guid.NewGuid(), ApplicationId=applicationId, JobPostingId=jobId, OrganisationId=orgId,
            RecipientAccountId=recipient?.UserAccountId, Status=recipient is null ? "Blocked" : "Queued", ErrorCode=recipient is null ? "NO_RECIPIENT" : null,
            CreatedAt=now, NextAttemptAt=now };
    }
    public void Claim(DateTime now) { Status="Processing"; Attempts++; LeaseUntil=now.AddMinutes(2); }
    public void Accept(string? providerId, DateTime now) { Status="Accepted"; AcceptedAt=now; ProviderMessageId=providerId; ErrorCode=null; LeaseUntil=null; }
    public void Fail(string code, bool retry, DateTime now)
    {
        ErrorCode=code; Status=retry && Attempts<5 ? "Retry" : "Failed";
        NextAttemptAt=now.AddSeconds(Math.Min(3600,30*Math.Pow(2,Attempts-1))); LeaseUntil=null;
    }
}
