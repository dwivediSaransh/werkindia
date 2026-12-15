using HotChocolate.Types;
using IndiaWorks.Application.Features.E04.Implement;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// GraphQL enum type for the add-on type.
/// </summary>
public sealed class AddOnTypeEnumType : EnumType<AddOnType>
{
    protected override void Configure(IEnumTypeDescriptor<AddOnType> descriptor)
    {
        descriptor.Name("AddOnType");
    }
}