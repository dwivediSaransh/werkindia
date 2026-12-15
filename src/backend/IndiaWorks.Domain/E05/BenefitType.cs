using System;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// A cataloged benefit type available for job postings.
/// Covers PF, ESI, insurance, food, accommodation, transport and similar structured benefits.
/// </summary>
public sealed class BenefitType
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = default!; // PF / ESI / Insurance / Food / Accommodation / Transport
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private BenefitType() { }

    public static BenefitType Create(
        string code,
        string name,
        string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return new BenefitType
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Description = description?.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    public void Update(string name, string? description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        Description = description?.Trim();
        UpdatedAt = DateTime.UtcNow;
    }
}
