using System;
using IndiaWorks.Domain.E12;

namespace IndiaWorks.Api.GraphQL.E12.Types;

public sealed class PromotionProductType
{
    public PromotionProductType(PromotionProduct product)
    {
        Id = product.Id;
        PlacementType = product.PlacementType;
        Duration = product.Duration;
        CreditCost = product.CreditCost;
        BoundedMaxBoost = product.BoundedMaxBoost;
        StartDate = product.StartDate;
        EndDate = product.EndDate;
        Status = product.Status;
    }

    public Guid Id { get; }
    public PlacementType PlacementType { get; }
    public int Duration { get; } // in days
    public decimal CreditCost { get; }
    public int BoundedMaxBoost { get; }
    public DateTime? StartDate { get; }
    public DateTime? EndDate { get; }
    public PromotionStatus Status { get; }

    // Schema reference compatibility
    public string Code => PlacementType.ToString().ToLowerInvariant();
    public string Name => $"{PlacementType} Promotion";
    public int DefaultDurationHours => Duration * 24;
    public decimal MaxBoost => BoundedMaxBoost;
}