using System;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Api.GraphQL.E05.Types;

/// <summary>
/// Payload returned by the updateJobDraft mutation.
/// </summary>
public sealed record UpdateJobDraftPayload
{
    public bool IsSuccess { get; init; }
    public Guid? JobPostingId { get; init; }
    public string? Title { get; init; }
    public string? Status { get; init; }
    public Guid? OrganisationId { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
    public string? ErrorField { get; init; }
}

public sealed class UpdateJobDraftPayloadType : ObjectType<UpdateJobDraftPayload>
{
    protected override void Configure(IObjectTypeDescriptor<UpdateJobDraftPayload> descriptor)
    {
        descriptor.Field(p => p.IsSuccess).Type<NonNullType<BooleanType>>();
        descriptor.Field(p => p.JobPostingId).Type<UuidType>();
        descriptor.Field(p => p.Title).Type<StringType>();
        descriptor.Field(p => p.Status).Type<StringType>();
        descriptor.Field(p => p.OrganisationId).Type<UuidType>();
        descriptor.Field(p => p.ErrorCode).Type<StringType>();
        descriptor.Field(p => p.ErrorMessage).Type<StringType>();
        descriptor.Field(p => p.ErrorField).Type<StringType>();
    }
}
