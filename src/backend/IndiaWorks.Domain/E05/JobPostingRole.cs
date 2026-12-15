using System;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Attaches canonical role / specialisation / work-context taxonomy
/// to a JobPosting. One posting carries one role assignment.
/// </summary>
public sealed class JobPostingRole
{
    public Guid JobPostingId { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    public long RoleId { get; private set; }
    public Role Role { get; private set; } = default!;

    public long? SpecialisationId { get; private set; }
    public Specialisation? Specialisation { get; private set; }

    public long? WorkContextId { get; private set; }
    public WorkContext? WorkContext { get; private set; }

    private JobPostingRole() { }

    public static JobPostingRole Create(
        Guid jobPostingId,
        long roleId,
        long? specialisationId = null,
        long? workContextId = null)
    {
        return new JobPostingRole
        {
            JobPostingId = jobPostingId,
            RoleId = roleId,
            SpecialisationId = specialisationId,
            WorkContextId = workContextId
        };
    }

    public void SetSpecialisation(long? specialisationId)
    {
        SpecialisationId = specialisationId;
    }

    public void SetRole(long roleId)
    {
        RoleId = roleId;
    }

    public void SetWorkContext(long? workContextId)
    {
        WorkContextId = workContextId;
    }
}
