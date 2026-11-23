using System;
using System.Collections.Generic;

namespace IndiaWorks.Domain.E10;

/// <summary>
/// CRM relationship stages between an employer organisation and a candidate.
/// </summary>
public static class RelationshipStage
{
    public const string New = "NEW";
    public const string Saved = "SAVED";
    public const string Contacted = "CONTACTED";
    public const string Responded = "RESPONDED";
    public const string Screening = "SCREENING";
    public const string Interviewing = "INTERVIEWING";
    public const string Offered = "OFFERED";
    public const string Hired = "HIRED";
    public const string Rejected = "REJECTED";
    public const string Archived = "ARCHIVED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        New, Saved, Contacted, Responded, Screening, Interviewing, Offered, Hired, Rejected, Archived
    };

    public static bool IsValid(string? stage) => stage != null && All.Contains(stage);
}

/// <summary>
/// Source attribution for how the candidate entered the employer's talent pool.
/// </summary>
public static class RelationshipSource
{
    public const string Application = "APPLICATION";
    public const string Search = "SEARCH";
    public const string Reveal = "REVEAL";
    public const string Referral = "REFERRAL";
    public const string Import = "IMPORT";
    public const string Direct = "DIRECT";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Application, Search, Reveal, Referral, Import, Direct
    };

    public static bool IsValid(string? source) => source != null && All.Contains(source);
}
