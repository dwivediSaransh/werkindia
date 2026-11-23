using System;
using System.Collections.Generic;
using System.Text.Json;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Domain.E10;

public static class OfferStatus
{
    public const string Draft = "DRAFT";
    public const string Sent = "SENT";
    public const string Accepted = "ACCEPTED";
    public const string Declined = "DECLINED";
    public const string Withdrawn = "WITHDRAWN";
    public const string Expired = "EXPIRED";

    private static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        Draft, Sent, Accepted, Declined, Withdrawn, Expired
    };

    public static bool IsValid(string? status) => !string.IsNullOrWhiteSpace(status) && All.Contains(status);
}

/// <summary>
/// Application-linked job offer entity tracking compensation terms, proposed start date,
/// expiration, and candidate response lifecycle.
/// </summary>
public sealed class JobOffer
{
    public const int MaxStatusLength = 20;
    public const int MaxNotesLength = 2000;

    public Guid Id { get; private set; }
    public Guid CandidateApplicationId { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid CreatedByUserAccountId { get; private set; }
    public string Status { get; private set; } = OfferStatus.Draft;
    public string? OfferedCompensationJson { get; private set; }
    public DateOnly? ProposedStartDate { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime? RespondedAt { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigations
    public CandidateApplication? CandidateApplication { get; private set; }
    public Organisation? Organisation { get; private set; }
    public UserAccount? CreatedByUserAccount { get; private set; }

    private JobOffer() { }

    public static JobOffer Create(
        Guid candidateApplicationId,
        Guid organisationId,
        Guid createdByUserAccountId,
        string? offeredCompensationJson = null,
        DateOnly? proposedStartDate = null,
        DateTime? expiresAt = null,
        string? notes = null,
        string status = OfferStatus.Draft,
        DateTime? createdAt = null)
    {
        if (candidateApplicationId == Guid.Empty)
            throw new ArgumentException("CandidateApplicationId cannot be empty.", nameof(candidateApplicationId));
        if (organisationId == Guid.Empty)
            throw new ArgumentException("OrganisationId cannot be empty.", nameof(organisationId));
        if (createdByUserAccountId == Guid.Empty)
            throw new ArgumentException("CreatedByUserAccountId cannot be empty.", nameof(createdByUserAccountId));

        ValidateCompensationJson(offeredCompensationJson);

        if (!string.IsNullOrWhiteSpace(status) && !OfferStatus.IsValid(status))
            throw new ArgumentException($"Invalid offer status: '{status}'.", nameof(status));

        if (notes?.Length > MaxNotesLength)
            throw new ArgumentException($"Notes cannot exceed {MaxNotesLength} characters.", nameof(notes));

        var now = createdAt ?? DateTime.UtcNow;
        var initialStatus = string.IsNullOrWhiteSpace(status) ? OfferStatus.Draft : status.Trim().ToUpperInvariant();

        return new JobOffer
        {
            Id = Guid.NewGuid(),
            CandidateApplicationId = candidateApplicationId,
            OrganisationId = organisationId,
            CreatedByUserAccountId = createdByUserAccountId,
            Status = initialStatus,
            OfferedCompensationJson = string.IsNullOrWhiteSpace(offeredCompensationJson) ? null : offeredCompensationJson.Trim(),
            ProposedStartDate = proposedStartDate,
            ExpiresAt = expiresAt,
            SentAt = initialStatus == OfferStatus.Sent ? now : null,
            RespondedAt = null,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedAt = now,
            UpdatedAt = null
        };
    }

    public void Send(DateTime? expiresAt = null, DateTime? sentAt = null)
    {
        if (Status == OfferStatus.Accepted)
            throw new InvalidOperationException("Cannot send an already accepted offer.");
        if (Status == OfferStatus.Declined)
            throw new InvalidOperationException("Cannot send a declined offer.");
        if (Status == OfferStatus.Withdrawn)
            throw new InvalidOperationException("Cannot send a withdrawn offer.");
        if (Status == OfferStatus.Expired)
            throw new InvalidOperationException("Cannot send an expired offer.");

        var now = sentAt ?? DateTime.UtcNow;
        Status = OfferStatus.Sent;
        SentAt = now;
        if (expiresAt.HasValue)
            ExpiresAt = expiresAt.Value;
        UpdatedAt = now;
    }

    public void Accept(DateTime? respondedAt = null, string? notes = null)
    {
        if (Status == OfferStatus.Accepted)
            return;
        if (Status == OfferStatus.Declined)
            throw new InvalidOperationException("Cannot accept a declined offer.");
        if (Status == OfferStatus.Withdrawn)
            throw new InvalidOperationException("Cannot accept a withdrawn offer.");
        if (Status == OfferStatus.Expired)
            throw new InvalidOperationException("Cannot accept an expired offer.");

        var now = respondedAt ?? DateTime.UtcNow;
        Status = OfferStatus.Accepted;
        RespondedAt = now;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = string.IsNullOrWhiteSpace(Notes) ? notes.Trim() : $"{Notes}\n{notes.Trim()}";
        }
        UpdatedAt = now;
    }

    public void Decline(string? reason = null, DateTime? respondedAt = null)
    {
        if (Status == OfferStatus.Declined)
            return;
        if (Status == OfferStatus.Accepted)
            throw new InvalidOperationException("Cannot decline an already accepted offer.");
        if (Status == OfferStatus.Withdrawn)
            throw new InvalidOperationException("Cannot decline a withdrawn offer.");

        var now = respondedAt ?? DateTime.UtcNow;
        Status = OfferStatus.Declined;
        RespondedAt = now;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            Notes = string.IsNullOrWhiteSpace(Notes)
                ? $"Declined: {reason.Trim()}"
                : $"{Notes}\nDeclined: {reason.Trim()}";
        }
        UpdatedAt = now;
    }

    public void Withdraw(string? reason = null, DateTime? withdrawnAt = null)
    {
        if (Status == OfferStatus.Withdrawn)
            return;
        if (Status == OfferStatus.Accepted)
            throw new InvalidOperationException("Cannot withdraw an accepted offer.");

        var now = withdrawnAt ?? DateTime.UtcNow;
        Status = OfferStatus.Withdrawn;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            Notes = string.IsNullOrWhiteSpace(Notes)
                ? $"Withdrawn: {reason.Trim()}"
                : $"{Notes}\nWithdrawn: {reason.Trim()}";
        }
        UpdatedAt = now;
    }

    public void Expire(DateTime? expiredAt = null)
    {
        if (Status == OfferStatus.Expired)
            return;
        if (Status == OfferStatus.Accepted)
            throw new InvalidOperationException("Cannot expire an accepted offer.");

        Status = OfferStatus.Expired;
        UpdatedAt = expiredAt ?? DateTime.UtcNow;
    }

    public void UpdateTerms(
        DateOnly? proposedStartDate,
        DateTime? expiresAt,
        string? offeredCompensationJson,
        string? notes = null,
        DateTime? updatedAt = null)
    {
        if (Status != OfferStatus.Draft && Status != OfferStatus.Sent)
            throw new InvalidOperationException($"Cannot update offer terms when in status '{Status}'.");

        ValidateCompensationJson(offeredCompensationJson);

        ProposedStartDate = proposedStartDate;
        ExpiresAt = expiresAt;
        OfferedCompensationJson = string.IsNullOrWhiteSpace(offeredCompensationJson) ? null : offeredCompensationJson.Trim();
        if (notes != null)
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        UpdatedAt = updatedAt ?? DateTime.UtcNow;
    }

    private static void ValidateCompensationJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return;

        try
        {
            using var doc = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new ArgumentException($"OfferedCompensationJson must be valid JSON: {ex.Message}", nameof(json), ex);
        }
    }
}
