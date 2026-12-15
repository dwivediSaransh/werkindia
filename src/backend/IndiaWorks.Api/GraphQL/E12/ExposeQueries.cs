using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E12.Types;
using IndiaWorks.Application.Features.E12.Implement;
using IndiaWorks.Domain.E12;
using Microsoft.AspNetCore.Http;

namespace IndiaWorks.Api.GraphQL.E12;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class PromotionProductQueries
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PromotionProductQueries(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<IReadOnlyList<PromotionProductType>> GetPromotionProducts(
        [Service] IPromotionProductRepository promotionProductRepository,
        [ID] Guid? organisationId = null,
        CancellationToken ct = default)
    {
        var products = await promotionProductRepository.GetActiveProductsAsync(ct);
        return products.Select(p => new PromotionProductType(p)).ToList();
    }
}