using System;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// A credential requirement for a JobPosting. One posting can carry multiple credential requirements.
/// References the canonical CredentialType taxonomy entity with RequirementLevel and ApplicationGate.
/// </summary>
public sealed class JobCredentialRequirement
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    public long CredentialTypeId { get; private set; }
    public CredentialType CredentialType { get; private set; } = default!;

    public RequirementLevel Level { get; private set; }
    public ApplicationGate ApplicationGate { get; private set; }

    private JobCredentialRequirement() { }

    public static JobCredentialRequirement Create(
        Guid jobPostingId,
        long credentialTypeId,
        RequirementLevel level = RequirementLevel.Required,
        ApplicationGate applicationGate = ApplicationGate.Warn)
    {
        return new JobCredentialRequirement
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            CredentialTypeId = credentialTypeId,
            Level = level,
            ApplicationGate = applicationGate
        };
    }

    public void Update(
        long credentialTypeId,
        RequirementLevel level,
        ApplicationGate applicationGate)
    {
        CredentialTypeId = credentialTypeId;
        Level = level;
        ApplicationGate = applicationGate;
    }
}