using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Application.Features.E07.Implement;

public sealed record JobSearchParseResult(
    bool IsSuccess,
    JobSearchCriteria? Criteria,
    string? ErrorCode = null,
    string? ErrorMessage = null
)
{
    public static JobSearchParseResult Success(JobSearchCriteria criteria) =>
        new(true, criteria);

    public static JobSearchParseResult Failure(string errorCode, string message) =>
        new(false, null, errorCode, message);
}

/// <summary>
/// Validates and parses external client JobSearchInput into normalized internal SearchCriteria.
/// Strictly rejects contradictory filters and malformed cursor representations.
/// </summary>
public sealed class JobSearchInputParser
{
    public JobSearchParseResult Parse(JobSearchInput? input, DateTime? referenceTimeUtc = null)
    {
        if (input == null)
        {
            return JobSearchParseResult.Success(new JobSearchCriteria(
                Query: null,
                JobFamilyIds: null,
                WorkContextIds: null,
                RoleIds: null,
                SpecialisationIds: null,
                OrganisationIndustryCodes: null,
                EmployerSectors: null,
                EducationLevelCodes: null,
                ShiftTypes: null,
                MinExperienceMonths: null,
                MaxExperienceMonths: null,
                EngagementModes: null,
                WorkModes: null,
                HiringUrgencies: null,
                GeographyIds: null,
                Latitude: null,
                Longitude: null,
                RadiusKm: null,
                MonthlyMinSalary: null,
                MonthlyMaxSalary: null,
                PostedAfterUtc: null,
                EmployeeBands: null,
                VerifiedEmployerOnly: false,
                DirectEmployerOnly: false,
                FresherFriendly: null,
                HasImmediateCall: null,
                HasWhatsAppContact: null,
                SkillIds: null,
                LanguageIds: null,
                LanguageCodes: null,
                CredentialTypeIds: null,
                AssetTypeIds: null,
                BenefitTypeIds: null,
                BenefitCodes: null,
                SourceTypes: null,
                Sort: JobSort.Relevance,
                Cursor: null,
                PageSize: 20
            ));
        }

        var now = referenceTimeUtc ?? DateTime.UtcNow;

        if (input.Location is { } location &&
            (location.Latitude.HasValue != location.Longitude.HasValue ||
             location.Latitude is < -90 or > 90 || location.Longitude is < -180 or > 180 ||
             location.RadiusKm is < 0 || (location.RadiusKm.HasValue && !location.Latitude.HasValue)))
        {
            return JobSearchParseResult.Failure(JobSearchErrorCodes.InvalidFilter,
                "Radius search requires valid latitude and longitude and a non-negative radius.");
        }

        List<PayFrequency>? payFrequencies = null;
        if (input.Salary?.PayFrequencies is { Count: > 0 } requestedFrequencies)
        {
            payFrequencies = new List<PayFrequency>(requestedFrequencies.Count);
            foreach (var value in requestedFrequencies)
            {
                if (!Enum.TryParse<PayFrequency>(value, true, out var frequency) || !Enum.IsDefined(frequency))
                    return JobSearchParseResult.Failure(JobSearchErrorCodes.InvalidFilter, "Unknown pay frequency.");
                payFrequencies.Add(frequency);
            }
        }

        // 1. Pagination validation
        int pageSize = 20;
        if (input.First.HasValue)
        {
            if (input.First.Value <= 0 || input.First.Value > 100)
            {
                return JobSearchParseResult.Failure(
                    JobSearchErrorCodes.InvalidFilter,
                    "Page size (First) must be between 1 and 100.");
            }
            pageSize = input.First.Value;
        }

        // 2. Cursor validation
        JobSearchCursor? cursor = null;
        if (!string.IsNullOrWhiteSpace(input.After))
        {
            if (!JobSearchCursor.TryDecode(input.After, input.Sort, out cursor, out var cursorError) || cursor == null)
            {
                return JobSearchParseResult.Failure(
                    JobSearchErrorCodes.InvalidCursor,
                    $"Cursor is malformed or invalid: {cursorError}");
            }
        }

        // 3. Salary validation and normalization
        decimal? minSalary = input.Salary?.MonthlyMin;
        decimal? maxSalary = input.Salary?.MonthlyMax;

        if (input.Salary?.MinimumMonthlyEquivalent.HasValue == true)
        {
            var eq = input.Salary.MinimumMonthlyEquivalent.Value;
            if (eq < 0)
            {
                return JobSearchParseResult.Failure(
                    JobSearchErrorCodes.InvalidFilter,
                    "Minimum monthly equivalent salary cannot be negative.");
            }
            minSalary = Math.Max(minSalary ?? 0m, eq);
        }

        if (minSalary.HasValue && minSalary.Value < 0)
        {
            return JobSearchParseResult.Failure(
                JobSearchErrorCodes.InvalidFilter,
                "Minimum salary cannot be negative.");
        }

        if (maxSalary.HasValue && maxSalary.Value < 0)
        {
            return JobSearchParseResult.Failure(
                JobSearchErrorCodes.InvalidFilter,
                "Maximum salary cannot be negative.");
        }

        if (minSalary.HasValue && maxSalary.HasValue && minSalary.Value > maxSalary.Value)
        {
            return JobSearchParseResult.Failure(
                JobSearchErrorCodes.InvalidFilter,
                "Minimum salary cannot exceed maximum salary.");
        }

        // 4. Experience validation and normalization
        int? minExp = input.Experience?.MinMonths;
        int? maxExp = input.Experience?.MaxMonths;

        if (minExp.HasValue && minExp.Value < 0)
        {
            return JobSearchParseResult.Failure(
                JobSearchErrorCodes.InvalidFilter,
                "Minimum experience months cannot be negative.");
        }

        if (maxExp.HasValue && maxExp.Value < 0)
        {
            return JobSearchParseResult.Failure(
                JobSearchErrorCodes.InvalidFilter,
                "Maximum experience months cannot be negative.");
        }

        if (minExp.HasValue && maxExp.HasValue && minExp.Value > maxExp.Value)
        {
            return JobSearchParseResult.Failure(
                JobSearchErrorCodes.InvalidFilter,
                "Minimum experience months cannot exceed maximum experience months.");
        }

        // Experience bucket defaults if bounds omitted
        if (!minExp.HasValue && !maxExp.HasValue && !string.IsNullOrWhiteSpace(input.Experience?.Bucket))
        {
            var bucket = input.Experience.Bucket.ToUpperInvariant();
            switch (bucket)
            {
                case "FRESHER":
                case "0-1":
                    minExp = 0;
                    maxExp = 12;
                    break;
                case "1-3":
                    minExp = 12;
                    maxExp = 36;
                    break;
                case "3-5":
                    minExp = 36;
                    maxExp = 60;
                    break;
                case "5+":
                    minExp = 60;
                    break;
            }
        }



        // 7. Posted date normalization
        DateTime? postedAfterUtc = null;
        if (input.PostedWithin.HasValue)
        {
            postedAfterUtc = input.PostedWithin.Value switch
            {
                SearchDatePosted.Last24Hours => now.AddHours(-24),
                SearchDatePosted.Last3Days => now.AddDays(-3),
                SearchDatePosted.Last7Days => now.AddDays(-7),
                SearchDatePosted.Last30Days => now.AddDays(-30),
                _ => null
            };
        }

        // 8. Clean query string
        var cleanQuery = string.IsNullOrWhiteSpace(input.Query) ? null : input.Query.Trim();

        // Workplace tags are a legacy alias for canonical work modes. Map them explicitly
        // rather than silently dropping them or treating unknown values as an empty filter.
        var workModes = new List<WorkMode>();
        if (input.WorkModes is { Count: > 0 }) workModes.AddRange(input.WorkModes);
        if (input.WorkplaceTags is { Count: > 0 })
        {
            foreach (var tag in input.WorkplaceTags)
            {
                if (!Enum.TryParse<WorkMode>(tag, ignoreCase: true, out var mode) || !Enum.IsDefined(mode))
                {
                    return JobSearchParseResult.Failure(
                        JobSearchErrorCodes.InvalidFilter,
                        $"Unknown workplace tag '{tag}'. Use a canonical work mode: Onsite, Field, Remote, Hybrid or HomeBased.");
                }
                if (!workModes.Contains(mode)) workModes.Add(mode);
            }
        }

        var criteria = new JobSearchCriteria(
            Query: cleanQuery,
            JobFamilyIds: input.JobFamilyIds?.Count > 0 ? input.JobFamilyIds : null,
            WorkContextIds: input.WorkContextIds?.Count > 0 ? input.WorkContextIds : null,
            RoleIds: input.RoleIds?.Count > 0 ? input.RoleIds : null,
            SpecialisationIds: input.SpecialisationIds?.Count > 0 ? input.SpecialisationIds : null,
            OrganisationIndustryCodes: input.OrganisationIndustryCodes?.Count > 0 ? input.OrganisationIndustryCodes : null,
            EmployerSectors: input.EmployerSectors?.Count > 0 ? input.EmployerSectors : null,
            EducationLevelCodes: input.EducationLevelCodes?.Count > 0 ? input.EducationLevelCodes : null,
            ShiftTypes: input.ShiftTypes?.Count > 0 ? input.ShiftTypes : null,
            MinExperienceMonths: minExp,
            MaxExperienceMonths: maxExp,
            EngagementModes: input.EngagementTypes?.Count > 0 ? input.EngagementTypes : null,
            WorkModes: workModes.Count > 0 ? workModes : null,
            HiringUrgencies: input.HiringUrgency?.Count > 0 ? input.HiringUrgency : null,
            GeographyIds: input.Location?.GeographyIds?.Count > 0 ? input.Location.GeographyIds : null,
            Latitude: input.Location?.Latitude,
            Longitude: input.Location?.Longitude,
            RadiusKm: input.Location?.RadiusKm,
            MonthlyMinSalary: minSalary,
            MonthlyMaxSalary: maxSalary,
            PostedAfterUtc: postedAfterUtc,
            EmployeeBands: input.EmployeeBands?.Count > 0 ? input.EmployeeBands : null,
            SourceTypes: input.SourceTypes?.Count > 0 ? input.SourceTypes : null,
            VerifiedEmployerOnly: input.VerifiedEmployerOnly ?? false,
            DirectEmployerOnly: input.DirectEmployerOnly ?? false,
            FresherFriendly: input.FresherFriendly,
            HasImmediateCall: input.HasImmediateCall,
            HasWhatsAppContact: input.HasWhatsAppContact,
            SkillIds: input.SkillIds?.Count > 0 ? input.SkillIds : null,
            LanguageIds: input.LanguageIds?.Count > 0 ? input.LanguageIds : null,
            LanguageCodes: input.LanguageCodes?.Count > 0 ? input.LanguageCodes : null,
            CredentialTypeIds: input.CredentialTypeIds?.Count > 0 ? input.CredentialTypeIds : null,
            AssetTypeIds: input.AssetTypeIds?.Count > 0 ? input.AssetTypeIds : null,
            BenefitTypeIds: input.BenefitTypeIds?.Count > 0 ? input.BenefitTypeIds : null,
            BenefitCodes: input.BenefitCodes?.Count > 0 ? input.BenefitCodes : null,
            Sort: input.Sort,
            Cursor: cursor,
            PageSize: pageSize
        )
        {
            CourseCodes = input.EducationCourseCodes,
            PayFrequencies = payFrequencies,
            IncludeIncentive = input.Salary?.IncludeIncentive,
            BonusOffered = input.Salary?.BonusOffered
        };

        // Validate that Distance sort requires coordinates
        if (criteria.Sort == JobSort.Distance && (!criteria.Latitude.HasValue || !criteria.Longitude.HasValue))
        {
            return JobSearchParseResult.Failure(JobSearchErrorCodes.InvalidFilter, "Distance sort requires latitude and longitude.");
        }

        return JobSearchParseResult.Success(criteria);
    }
}
