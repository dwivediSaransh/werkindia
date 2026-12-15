using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E02;

namespace IndiaWorks.Domain.E10;

/// <summary>
/// Organisation-owned reusable candidate categorization tag.
/// Invariant: Unique per (OrganisationId, Name). Max length: 80 characters.
/// </summary>
public sealed class EmployerCandidateTag
{
    public const int MaxNameLength = 80;

    private readonly List<EmployerCandidateTagAssignment> _assignments = new();

    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    // Navigations
    public Organisation? Organisation { get; private set; }
    public IReadOnlyCollection<EmployerCandidateTagAssignment> Assignments => _assignments.AsReadOnly();

    private EmployerCandidateTag() { }

    public static EmployerCandidateTag Create(
        Guid organisationId,
        string name,
        DateTime? createdAt = null)
    {
        if (organisationId == Guid.Empty)
            throw new ArgumentException("OrganisationId cannot be empty.", nameof(organisationId));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Tag name cannot be empty or whitespace.", nameof(name));

        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
            throw new ArgumentException($"Tag name exceeds maximum length of {MaxNameLength} characters.", nameof(name));

        return new EmployerCandidateTag
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            Name = trimmed,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
    }
}
