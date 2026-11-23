using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E05.Implement;

namespace IndiaWorks.Api.GraphQL.E05.Types;

public sealed class RoleTemplateDefaultRequirementType
{
    public string RequirementType { get; set; } = default!;
    public string Value { get; set; } = default!;
    public string Level { get; set; } = default!;
    public string Gate { get; set; } = default!;
    public string? Question { get; set; }
}

public sealed class RoleTemplateDefaultRequirementTypeType : ObjectType<RoleTemplateDefaultRequirementType>
{
    protected override void Configure(IObjectTypeDescriptor<RoleTemplateDefaultRequirementType> descriptor)
    {
        descriptor.Field(t => t.RequirementType).Type<NonNullType<StringType>>();
        descriptor.Field(t => t.Value).Type<NonNullType<StringType>>();
        descriptor.Field(t => t.Level).Type<NonNullType<StringType>>();
        descriptor.Field(t => t.Gate).Type<NonNullType<StringType>>();
        descriptor.Field(t => t.Question).Type<StringType>();
    }
}

public sealed class RoleTemplateDefaultRequirementsPayload
{
    public bool IsSuccess { get; set; }
    public long RoleId { get; set; }
    public long? SpecialisationId { get; set; }
    public long? WorkContextId { get; set; }
    public IReadOnlyList<RoleTemplateDefaultRequirementType> DefaultRequirements { get; set; } = [];
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class RoleTemplateDefaultRequirementsPayloadType : ObjectType<RoleTemplateDefaultRequirementsPayload>
{
    protected override void Configure(IObjectTypeDescriptor<RoleTemplateDefaultRequirementsPayload> descriptor)
    {
        descriptor.Field(p => p.IsSuccess).Type<NonNullType<BooleanType>>();
        descriptor.Field(p => p.RoleId).Type<NonNullType<LongType>>();
        descriptor.Field(p => p.SpecialisationId).Type<LongType>();
        descriptor.Field(p => p.WorkContextId).Type<LongType>();
        descriptor.Field(p => p.DefaultRequirements).Type<NonNullType<ListType<NonNullType<RoleTemplateDefaultRequirementTypeType>>>>();
        descriptor.Field(p => p.ErrorCode).Type<StringType>();
        descriptor.Field(p => p.ErrorMessage).Type<StringType>();
    }
}