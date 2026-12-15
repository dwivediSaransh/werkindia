using IndiaWorks.Domain.E05;

namespace IndiaWorks.Api.GraphQL.E05.Types;

/// <summary>
/// Payload returned by job lifecycle mutations.
/// </summary>
public sealed record JobLifecyclePayload
{
    public bool IsSuccess { get; init; }
    public Guid? JobPostingId { get; init; }
    public string? Status { get; init; }
    public string? EventType { get; init; }
    public Guid? OrganisationId { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
}

public sealed class JobLifecyclePayloadType : ObjectType<JobLifecyclePayload>
{
    protected override void Configure(IObjectTypeDescriptor<JobLifecyclePayload> descriptor)
    {
        descriptor.Field(p => p.IsSuccess).Type<NonNullType<BooleanType>>();
        descriptor.Field(p => p.JobPostingId).Type<UuidType>();
        descriptor.Field(p => p.Status).Type<StringType>();
        descriptor.Field(p => p.EventType).Type<StringType>();
        descriptor.Field(p => p.OrganisationId).Type<UuidType>();
        descriptor.Field(p => p.ErrorCode).Type<StringType>();
        descriptor.Field(p => p.ErrorMessage).Type<StringType>();
    }
}
