using System;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// A bonus, incentive, or commission component attached to a CompensationPackage.
/// </summary>
public sealed class BonusComponent
{
    public Guid Id { get; private set; }
    public Guid CompensationPackageId { get; private set; }
    public string Type { get; private set; } = default!; // Bonus / Incentive / Commission
    public string Description { get; private set; } = default!;
    public decimal? Amount { get; private set; }
    public decimal? PercentOfGross { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation
    public CompensationPackage? CompensationPackage { get; private set; }

    private BonusComponent() { }

    public static BonusComponent Create(
        Guid compensationPackageId,
        string type,
        string description,
        decimal? amount = null,
        decimal? percentOfGross = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (amount.HasValue && amount.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be non-negative.");
        if (percentOfGross.HasValue && (percentOfGross.Value < 0 || percentOfGross.Value > 100))
            throw new ArgumentOutOfRangeException(nameof(percentOfGross), "Percent of gross must be between 0 and 100.");

        return new BonusComponent
        {
            Id = Guid.NewGuid(),
            CompensationPackageId = compensationPackageId,
            Type = type.Trim(),
            Description = description.Trim(),
            Amount = amount,
            PercentOfGross = percentOfGross,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    public void Update(
        string type,
        string description,
        decimal? amount,
        decimal? percentOfGross)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(type);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        if (amount.HasValue && amount.Value < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Amount must be non-negative.");
        if (percentOfGross.HasValue && (percentOfGross.Value < 0 || percentOfGross.Value > 100))
            throw new ArgumentOutOfRangeException(nameof(percentOfGross), "Percent of gross must be between 0 and 100.");

        Type = type.Trim();
        Description = description.Trim();
        Amount = amount;
        PercentOfGross = percentOfGross;
        UpdatedAt = DateTime.UtcNow;
    }
}