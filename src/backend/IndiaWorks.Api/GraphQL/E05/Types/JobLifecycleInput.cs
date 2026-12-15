namespace IndiaWorks.Api.GraphQL.E05.Types;

/// <summary>
/// Input for job lifecycle mutations (publish, pause, resume, close, markFilled).
/// </summary>
public sealed record JobLifecycleInput
{
    public Guid JobPostingId { get; init; }
    public Guid OrganisationId { get; init; }
    public Guid CallerUserAccountId { get; init; }
}
