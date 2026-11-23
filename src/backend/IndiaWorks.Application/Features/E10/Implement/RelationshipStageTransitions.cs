using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Implement;

/// <summary>
/// Domain stage transition validation rules for recruiting pipeline relationships.
/// Enforces valid stage progression, preventing invalid leaps (such as directly hiring from NEW/SAVED/CONTACTED)
/// while allowing re-opening from REJECTED/ARCHIVED, side steps, and terminal actions.
/// </summary>
public static class RelationshipStageTransitions
{
    private static readonly HashSet<string> AllowedInitialStages = new(StringComparer.OrdinalIgnoreCase)
    {
        RelationshipStage.New,
        RelationshipStage.Saved,
        RelationshipStage.Contacted,
        RelationshipStage.Screening
    };

    private static readonly Dictionary<string, HashSet<string>> AllowedTransitions = new(StringComparer.OrdinalIgnoreCase)
    {
        [RelationshipStage.New] = new(StringComparer.OrdinalIgnoreCase)
        {
            RelationshipStage.New,
            RelationshipStage.Saved,
            RelationshipStage.Contacted,
            RelationshipStage.Responded,
            RelationshipStage.Screening,
            RelationshipStage.Interviewing,
            RelationshipStage.Rejected,
            RelationshipStage.Archived
        },
        [RelationshipStage.Saved] = new(StringComparer.OrdinalIgnoreCase)
        {
            RelationshipStage.Saved,
            RelationshipStage.New,
            RelationshipStage.Contacted,
            RelationshipStage.Responded,
            RelationshipStage.Screening,
            RelationshipStage.Interviewing,
            RelationshipStage.Rejected,
            RelationshipStage.Archived
        },
        [RelationshipStage.Contacted] = new(StringComparer.OrdinalIgnoreCase)
        {
            RelationshipStage.Contacted,
            RelationshipStage.New,
            RelationshipStage.Saved,
            RelationshipStage.Responded,
            RelationshipStage.Screening,
            RelationshipStage.Interviewing,
            RelationshipStage.Rejected,
            RelationshipStage.Archived
        },
        [RelationshipStage.Responded] = new(StringComparer.OrdinalIgnoreCase)
        {
            RelationshipStage.Responded,
            RelationshipStage.Contacted,
            RelationshipStage.Screening,
            RelationshipStage.Interviewing,
            RelationshipStage.Rejected,
            RelationshipStage.Archived
        },
        [RelationshipStage.Screening] = new(StringComparer.OrdinalIgnoreCase)
        {
            RelationshipStage.Screening,
            RelationshipStage.Contacted,
            RelationshipStage.Interviewing,
            RelationshipStage.Offered,
            RelationshipStage.Rejected,
            RelationshipStage.Archived
        },
        [RelationshipStage.Interviewing] = new(StringComparer.OrdinalIgnoreCase)
        {
            RelationshipStage.Interviewing,
            RelationshipStage.Screening,
            RelationshipStage.Offered,
            RelationshipStage.Hired,
            RelationshipStage.Rejected,
            RelationshipStage.Archived
        },
        [RelationshipStage.Offered] = new(StringComparer.OrdinalIgnoreCase)
        {
            RelationshipStage.Offered,
            RelationshipStage.Interviewing,
            RelationshipStage.Hired,
            RelationshipStage.Rejected,
            RelationshipStage.Archived
        },
        [RelationshipStage.Hired] = new(StringComparer.OrdinalIgnoreCase)
        {
            RelationshipStage.Hired,
            RelationshipStage.Offered,
            RelationshipStage.Rejected,
            RelationshipStage.Archived
        },
        [RelationshipStage.Rejected] = new(StringComparer.OrdinalIgnoreCase)
        {
            RelationshipStage.Rejected,
            RelationshipStage.New,
            RelationshipStage.Saved,
            RelationshipStage.Contacted,
            RelationshipStage.Screening,
            RelationshipStage.Interviewing,
            RelationshipStage.Archived
        },
        [RelationshipStage.Archived] = new(StringComparer.OrdinalIgnoreCase)
        {
            RelationshipStage.Archived,
            RelationshipStage.New,
            RelationshipStage.Saved,
            RelationshipStage.Contacted,
            RelationshipStage.Screening,
            RelationshipStage.Interviewing,
            RelationshipStage.Rejected
        }
    };

    public static bool IsAllowedInitialStage(string stage)
    {
        return !string.IsNullOrWhiteSpace(stage) && AllowedInitialStages.Contains(stage);
    }

    public static bool CanTransition(string currentStage, string targetStage)
    {
        if (string.IsNullOrWhiteSpace(currentStage) || string.IsNullOrWhiteSpace(targetStage))
            return false;

        if (string.Equals(currentStage, targetStage, StringComparison.OrdinalIgnoreCase))
            return true;

        if (AllowedTransitions.TryGetValue(currentStage, out var allowed))
        {
            return allowed.Contains(targetStage);
        }

        return false;
    }

    public static IReadOnlyCollection<string> GetAllowedTransitions(string currentStage)
    {
        if (!string.IsNullOrWhiteSpace(currentStage) && AllowedTransitions.TryGetValue(currentStage, out var allowed))
        {
            return allowed;
        }

        return Array.Empty<string>();
    }
}
