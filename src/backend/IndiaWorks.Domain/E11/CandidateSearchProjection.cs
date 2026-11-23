using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E11;

/// <summary>
/// Denormalized professional candidate search projection for talent pool discovery.
/// Strictly excludes sensitive personal contact identifiers (phone, email, Aadhaar, PAN, national ID numbers).
/// </summary>
public sealed class CandidateSearchProjection
{
    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public Guid UserAccountId { get; private set; }

    /// <summary>
    /// Masked or sanitized display name (e.g. "Candidate 1234" or first name only). Never reveals raw contact data.
    /// </summary>
    public string? DisplayName { get; private set; }

    public CandidateProfileStatus ProfileStatus { get; private set; }
    public CandidateVisibilityStatus VisibilityStatus { get; private set; }
    public CandidateDiscoverability DiscoverabilityStatus { get; private set; }

    /// <summary>
    /// True only when ProfileStatus is Active and DiscoverabilityStatus is SearchableVerifiedEmployers.
    /// </summary>
    public bool IsSearchable { get; private set; }

    // Primary Occupation / Role
    public Guid? RoleId { get; private set; }
    public string? RoleName { get; private set; }
    public Guid? JobFamilyId { get; private set; }
    public string? JobFamilyName { get; private set; }
    public Guid? SpecialisationId { get; private set; }
    public string? SpecialisationName { get; private set; }
    public int ExperienceMonths { get; private set; }
    public decimal? CurrentSalary { get; private set; }
    public decimal? ExpectedSalary { get; private set; }
    public string Currency { get; private set; } = "INR";
    public int? NoticePeriodDays { get; private set; }

    // Location / Geography
    public Guid? PrimaryGeographyId { get; private set; }
    public string? City { get; private set; }
    public string? State { get; private set; }
    public string? District { get; private set; }
    public string? Pincode { get; private set; }
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }

    // Work preferences
    public WorkMode? PreferredWorkMode { get; private set; }
    public EngagementMode? PreferredEngagementMode { get; private set; }
    public bool WillingToRelocate { get; private set; }

    // Education
    public string? HighestEducationLevel { get; private set; }
    public string? EducationFieldOfStudy { get; private set; }

    // Verification & Quality
    public bool IsIdentityVerified { get; private set; }
    public bool IsMobileVerified { get; private set; }
    public bool IsEmailVerified { get; private set; }
    public bool IsCriminalCheckCleared { get; private set; }
    public int ProfileCompletenessPct { get; private set; }
    public string? VerificationFlagsCsv { get; private set; }

    // Timestamps
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? LastActiveAt { get; private set; }

    // Facet bridges
    public ICollection<CandidateSearchSkillBridge> Skills { get; private set; } = new List<CandidateSearchSkillBridge>();
    public ICollection<CandidateSearchLanguageBridge> Languages { get; private set; } = new List<CandidateSearchLanguageBridge>();
    public ICollection<CandidateSearchCredentialBridge> Credentials { get; private set; } = new List<CandidateSearchCredentialBridge>();
    public ICollection<CandidateSearchGeographyBridge> Geographies { get; private set; } = new List<CandidateSearchGeographyBridge>();
    public ICollection<CandidateSearchRoleBridge> Roles { get; private set; } = new List<CandidateSearchRoleBridge>();
    public ICollection<CandidateSearchWorkPreferenceBridge> WorkPreferences { get; private set; } = new List<CandidateSearchWorkPreferenceBridge>();

    private CandidateSearchProjection() { }

    public static CandidateSearchProjection Create(
        Guid candidateProfileId,
        Guid userAccountId,
        string? displayName = null,
        CandidateProfileStatus profileStatus = CandidateProfileStatus.Active,
        CandidateVisibilityStatus visibilityStatus = CandidateVisibilityStatus.Limited,
        CandidateDiscoverability discoverabilityStatus = CandidateDiscoverability.AppliedJobsOnly,
        Guid? roleId = null,
        string? roleName = null,
        Guid? jobFamilyId = null,
        string? jobFamilyName = null,
        Guid? specialisationId = null,
        string? specialisationName = null,
        int experienceMonths = 0,
        decimal? currentSalary = null,
        decimal? expectedSalary = null,
        string currency = "INR",
        int? noticePeriodDays = null,
        Guid? primaryGeographyId = null,
        string? city = null,
        string? state = null,
        string? district = null,
        string? pincode = null,
        decimal? latitude = null,
        decimal? longitude = null,
        WorkMode? preferredWorkMode = null,
        EngagementMode? preferredEngagementMode = null,
        bool willingToRelocate = false,
        string? highestEducationLevel = null,
        string? educationFieldOfStudy = null,
        bool isIdentityVerified = false,
        bool isMobileVerified = false,
        bool isEmailVerified = false,
        bool isCriminalCheckCleared = false,
        int profileCompletenessPct = 0,
        string? verificationFlagsCsv = null,
        DateTime? createdAt = null,
        DateTime? lastActiveAt = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        if (userAccountId == Guid.Empty)
            throw new ArgumentException("UserAccountId must not be empty.", nameof(userAccountId));

        if (experienceMonths < 0)
            throw new ArgumentException("ExperienceMonths cannot be negative.", nameof(experienceMonths));

        if (currentSalary.HasValue && currentSalary.Value < 0)
            throw new ArgumentException("CurrentSalary cannot be negative.", nameof(currentSalary));

        if (expectedSalary.HasValue && expectedSalary.Value < 0)
            throw new ArgumentException("ExpectedSalary cannot be negative.", nameof(expectedSalary));

        if (noticePeriodDays.HasValue && noticePeriodDays.Value < 0)
            throw new ArgumentException("NoticePeriodDays cannot be negative.", nameof(noticePeriodDays));

        if (profileCompletenessPct < 0 || profileCompletenessPct > 100)
            throw new ArgumentException("ProfileCompletenessPct must be between 0 and 100.", nameof(profileCompletenessPct));

        var now = DateTime.UtcNow;
        var isSearchable = profileStatus == CandidateProfileStatus.Active &&
                           discoverabilityStatus == CandidateDiscoverability.SearchableVerifiedEmployers;

        return new CandidateSearchProjection
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            UserAccountId = userAccountId,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim(),
            ProfileStatus = profileStatus,
            VisibilityStatus = visibilityStatus,
            DiscoverabilityStatus = discoverabilityStatus,
            IsSearchable = isSearchable,
            RoleId = roleId,
            RoleName = roleName?.Trim(),
            JobFamilyId = jobFamilyId,
            JobFamilyName = jobFamilyName?.Trim(),
            SpecialisationId = specialisationId,
            SpecialisationName = specialisationName?.Trim(),
            ExperienceMonths = experienceMonths,
            CurrentSalary = currentSalary,
            ExpectedSalary = expectedSalary,
            Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant(),
            NoticePeriodDays = noticePeriodDays,
            PrimaryGeographyId = primaryGeographyId,
            City = city?.Trim(),
            State = state?.Trim(),
            District = district?.Trim(),
            Pincode = pincode?.Trim(),
            Latitude = latitude,
            Longitude = longitude,
            PreferredWorkMode = preferredWorkMode,
            PreferredEngagementMode = preferredEngagementMode,
            WillingToRelocate = willingToRelocate,
            HighestEducationLevel = highestEducationLevel?.Trim(),
            EducationFieldOfStudy = educationFieldOfStudy?.Trim(),
            IsIdentityVerified = isIdentityVerified,
            IsMobileVerified = isMobileVerified,
            IsEmailVerified = isEmailVerified,
            IsCriminalCheckCleared = isCriminalCheckCleared,
            ProfileCompletenessPct = profileCompletenessPct,
            VerificationFlagsCsv = verificationFlagsCsv?.Trim(),
            CreatedAt = createdAt ?? now,
            UpdatedAt = null,
            LastActiveAt = lastActiveAt ?? now
        };
    }

    public void UpdateProfileStatus(CandidateProfileStatus profileStatus)
    {
        ProfileStatus = profileStatus;
        RecomputeSearchability();
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateDiscoverability(CandidateDiscoverability discoverability)
    {
        DiscoverabilityStatus = discoverability;
        RecomputeSearchability();
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdatePrimaryOccupation(
        Guid? roleId,
        string? roleName,
        Guid? jobFamilyId,
        string? jobFamilyName,
        Guid? specialisationId,
        string? specialisationName,
        int experienceMonths,
        decimal? currentSalary,
        decimal? expectedSalary,
        string? currency = null)
    {
        if (experienceMonths < 0)
            throw new ArgumentException("ExperienceMonths cannot be negative.", nameof(experienceMonths));

        if (currentSalary.HasValue && currentSalary.Value < 0)
            throw new ArgumentException("CurrentSalary cannot be negative.", nameof(currentSalary));

        if (expectedSalary.HasValue && expectedSalary.Value < 0)
            throw new ArgumentException("ExpectedSalary cannot be negative.", nameof(expectedSalary));

        RoleId = roleId;
        RoleName = roleName?.Trim();
        JobFamilyId = jobFamilyId;
        JobFamilyName = jobFamilyName?.Trim();
        SpecialisationId = specialisationId;
        SpecialisationName = specialisationName?.Trim();
        ExperienceMonths = experienceMonths;
        CurrentSalary = currentSalary;
        ExpectedSalary = expectedSalary;
        if (!string.IsNullOrWhiteSpace(currency))
            Currency = currency.Trim().ToUpperInvariant();

        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateLocation(
        Guid? primaryGeographyId,
        string? city,
        string? state,
        string? district,
        string? pincode,
        decimal? latitude = null,
        decimal? longitude = null)
    {
        PrimaryGeographyId = primaryGeographyId;
        City = city?.Trim();
        State = state?.Trim();
        District = district?.Trim();
        Pincode = pincode?.Trim();
        Latitude = latitude;
        Longitude = longitude;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdatePreferences(
        WorkMode? preferredWorkMode,
        EngagementMode? preferredEngagementMode,
        bool willingToRelocate,
        int? noticePeriodDays)
    {
        if (noticePeriodDays.HasValue && noticePeriodDays.Value < 0)
            throw new ArgumentException("NoticePeriodDays cannot be negative.", nameof(noticePeriodDays));

        PreferredWorkMode = preferredWorkMode;
        PreferredEngagementMode = preferredEngagementMode;
        WillingToRelocate = willingToRelocate;
        NoticePeriodDays = noticePeriodDays;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateEducation(string? highestEducationLevel, string? educationFieldOfStudy)
    {
        HighestEducationLevel = highestEducationLevel?.Trim();
        EducationFieldOfStudy = educationFieldOfStudy?.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateVerification(
        bool isIdentityVerified,
        bool isMobileVerified,
        bool isEmailVerified,
        bool isCriminalCheckCleared,
        int profileCompletenessPct,
        string? verificationFlagsCsv)
    {
        if (profileCompletenessPct < 0 || profileCompletenessPct > 100)
            throw new ArgumentException("ProfileCompletenessPct must be between 0 and 100.", nameof(profileCompletenessPct));

        IsIdentityVerified = isIdentityVerified;
        IsMobileVerified = isMobileVerified;
        IsEmailVerified = isEmailVerified;
        IsCriminalCheckCleared = isCriminalCheckCleared;
        ProfileCompletenessPct = profileCompletenessPct;
        VerificationFlagsCsv = verificationFlagsCsv?.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void TouchLastActive()
    {
        LastActiveAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddSkill(Guid skillId, string skillName) =>
        Skills.Add(CandidateSearchSkillBridge.Create(Id, skillId, skillName));

    public void AddLanguage(string languageCode, string languageName, string? proficiency = null) =>
        Languages.Add(CandidateSearchLanguageBridge.Create(Id, languageCode, languageName, proficiency));

    public void AddCredential(Guid credentialTypeId, string credentialTypeName, bool isVerified = false) =>
        Credentials.Add(CandidateSearchCredentialBridge.Create(Id, credentialTypeId, credentialTypeName, isVerified));

    public void AddGeography(Guid geographyId, string city, string state, string? district = null, string? pincode = null, decimal? latitude = null, decimal? longitude = null) =>
        Geographies.Add(CandidateSearchGeographyBridge.Create(Id, geographyId, city, state, district, pincode, latitude, longitude));

    public void AddRole(Guid roleId, string roleName, Guid? specialisationId = null, string? specialisationName = null, bool isPrimary = false) =>
        Roles.Add(CandidateSearchRoleBridge.Create(Id, roleId, roleName, specialisationId, specialisationName, isPrimary));

    public void AddWorkPreference(WorkMode workMode, EngagementMode engagementMode) =>
        WorkPreferences.Add(CandidateSearchWorkPreferenceBridge.Create(Id, workMode, engagementMode));

    private void RecomputeSearchability()
    {
        IsSearchable = ProfileStatus == CandidateProfileStatus.Active &&
                       DiscoverabilityStatus == CandidateDiscoverability.SearchableVerifiedEmployers;
    }

    public CandidateSearchReadModel ToReadModel()
    {
        var flags = string.IsNullOrWhiteSpace(VerificationFlagsCsv)
            ? Array.Empty<string>()
            : VerificationFlagsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return new CandidateSearchReadModel(
            Id: Id,
            CandidateProfileId: CandidateProfileId,
            UserAccountId: UserAccountId,
            DisplayName: DisplayName,
            ProfileStatus: ProfileStatus,
            VisibilityStatus: VisibilityStatus,
            DiscoverabilityStatus: DiscoverabilityStatus,
            IsSearchable: IsSearchable,
            RoleId: RoleId,
            RoleName: RoleName,
            JobFamilyId: JobFamilyId,
            JobFamilyName: JobFamilyName,
            SpecialisationId: SpecialisationId,
            SpecialisationName: SpecialisationName,
            ExperienceMonths: ExperienceMonths,
            CurrentSalary: CurrentSalary,
            ExpectedSalary: ExpectedSalary,
            Currency: Currency,
            NoticePeriodDays: NoticePeriodDays,
            PrimaryGeographyId: PrimaryGeographyId,
            City: City,
            State: State,
            District: District,
            Pincode: Pincode,
            PreferredWorkMode: PreferredWorkMode,
            PreferredEngagementMode: PreferredEngagementMode,
            WillingToRelocate: WillingToRelocate,
            HighestEducationLevel: HighestEducationLevel,
            IsIdentityVerified: IsIdentityVerified,
            IsMobileVerified: IsMobileVerified,
            IsEmailVerified: IsEmailVerified,
            ProfileCompletenessPct: ProfileCompletenessPct,
            VerificationFlags: flags,
            CreatedAt: CreatedAt,
            UpdatedAt: UpdatedAt,
            LastActiveAt: LastActiveAt
        );
    }
}

public static class CandidateSearchErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string InvalidFilter = "INVALID_FILTER";
    public const string InvalidCursor = "INVALID_CURSOR";
    public const string CandidateSearchNotEntitled = "CANDIDATE_SEARCH_NOT_ENTITLED";
}

public sealed record CandidateSearchReadModel(
    Guid Id,
    Guid CandidateProfileId,
    Guid UserAccountId,
    string? DisplayName,
    CandidateProfileStatus ProfileStatus,
    CandidateVisibilityStatus VisibilityStatus,
    CandidateDiscoverability DiscoverabilityStatus,
    bool IsSearchable,
    Guid? RoleId,
    string? RoleName,
    Guid? JobFamilyId,
    string? JobFamilyName,
    Guid? SpecialisationId,
    string? SpecialisationName,
    int ExperienceMonths,
    decimal? CurrentSalary,
    decimal? ExpectedSalary,
    string Currency,
    int? NoticePeriodDays,
    Guid? PrimaryGeographyId,
    string? City,
    string? State,
    string? District,
    string? Pincode,
    WorkMode? PreferredWorkMode,
    EngagementMode? PreferredEngagementMode,
    bool WillingToRelocate,
    string? HighestEducationLevel,
    bool IsIdentityVerified,
    bool IsMobileVerified,
    bool IsEmailVerified,
    int ProfileCompletenessPct,
    IReadOnlyList<string> VerificationFlags,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? LastActiveAt
);

public sealed record CandidateSearchFilter(
    Guid? JobPostingId = null,
    IReadOnlyCollection<Guid>? RoleIds = null,
    IReadOnlyCollection<Guid>? SpecialisationIds = null,
    IReadOnlyCollection<WorkMode>? WorkModes = null,
    IReadOnlyCollection<EngagementMode>? EngagementModes = null,
    string? City = null,
    string? State = null,
    Guid? GeographyId = null,
    int? MinExperienceMonths = null,
    int? MaxNoticePeriodDays = null,
    bool? VerifiedOnly = null,
    IReadOnlyCollection<string>? LanguageCodes = null,
    IReadOnlyCollection<Guid>? SkillIds = null,
    IReadOnlyCollection<Guid>? CredentialTypeIds = null
);

public enum CandidateSearchSort
{
    Experience,
    Newest,
    Salary
}

public sealed record CandidateSearchPageInfo(
    bool HasNextPage,
    bool HasPreviousPage,
    string? StartCursor,
    string? EndCursor
);

public sealed record CandidateSearchResultPage(
    IReadOnlyList<CandidateSearchReadModel> Items,
    int TotalCount,
    CandidateSearchPageInfo PageInfo
);

public sealed class CandidateSearchEngineResult
{
    public bool IsSuccess { get; }
    public CandidateSearchResultPage? Value { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }

    private CandidateSearchEngineResult(bool isSuccess, CandidateSearchResultPage? value, string? errorCode, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    public static CandidateSearchEngineResult Success(CandidateSearchResultPage page) => new(true, page, null, null);
    public static CandidateSearchEngineResult Failure(string errorCode, string errorMessage) => new(false, null, errorCode, errorMessage);
}

/// <summary>
/// Query evaluator for CandidateSearchProjection entities with deterministic tie-breaker sorting,
/// stable cursor encoding/decoding, and canonical machine-readable error handling.
/// </summary>
public static class CandidateSearchQueryEngine
{
    public static CandidateSearchEngineResult Execute(
        IEnumerable<CandidateSearchProjection> source,
        CandidateSearchFilter? filter,
        int first = 20,
        string? after = null,
        CandidateSearchSort sort = CandidateSearchSort.Experience)
    {
        if (first <= 0) first = 20;

        // 1. Validate filter
        if (filter != null)
        {
            if (filter.MinExperienceMonths.HasValue && filter.MinExperienceMonths.Value < 0)
            {
                return CandidateSearchEngineResult.Failure(CandidateSearchErrorCodes.InvalidFilter, "Minimum experience filter cannot be negative.");
            }

            if (filter.MaxNoticePeriodDays.HasValue && filter.MaxNoticePeriodDays.Value < 0)
            {
                return CandidateSearchEngineResult.Failure(CandidateSearchErrorCodes.InvalidFilter, "Maximum notice period filter cannot be negative.");
            }
        }

        // 2. Parse cursor if provided
        Guid? afterId = null;
        if (!string.IsNullOrWhiteSpace(after))
        {
            try
            {
                var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(after));
                var parts = decoded.Split('|');
                if (parts.Length != 2 || parts[0] != "candidate" || !Guid.TryParse(parts[1], out var parsedId))
                {
                    return CandidateSearchEngineResult.Failure(CandidateSearchErrorCodes.InvalidCursor, "Malformed pagination cursor.");
                }
                afterId = parsedId;
            }
            catch
            {
                return CandidateSearchEngineResult.Failure(CandidateSearchErrorCodes.InvalidCursor, "Invalid cursor encoding.");
            }
        }

        // 3. Base searchable predicate (mandatory candidate privacy & status gate)
        var query = source.Where(x => x.IsSearchable);

        // 4. Apply filter predicates
        if (filter != null)
        {
            if (filter.RoleIds != null && filter.RoleIds.Count > 0)
            {
                query = query.Where(x => (x.RoleId.HasValue && filter.RoleIds.Contains(x.RoleId.Value)) ||
                                         x.Roles.Any(r => filter.RoleIds.Contains(r.RoleId)));
            }

            if (filter.SpecialisationIds != null && filter.SpecialisationIds.Count > 0)
            {
                query = query.Where(x => (x.SpecialisationId.HasValue && filter.SpecialisationIds.Contains(x.SpecialisationId.Value)) ||
                                         x.Roles.Any(r => r.SpecialisationId.HasValue && filter.SpecialisationIds.Contains(r.SpecialisationId.Value)));
            }

            if (filter.WorkModes != null && filter.WorkModes.Count > 0)
            {
                query = query.Where(x => (x.PreferredWorkMode.HasValue && filter.WorkModes.Contains(x.PreferredWorkMode.Value)) ||
                                         x.WorkPreferences.Any(w => filter.WorkModes.Contains(w.WorkMode)));
            }

            if (filter.EngagementModes != null && filter.EngagementModes.Count > 0)
            {
                query = query.Where(x => (x.PreferredEngagementMode.HasValue && filter.EngagementModes.Contains(x.PreferredEngagementMode.Value)) ||
                                         x.WorkPreferences.Any(w => filter.EngagementModes.Contains(w.EngagementMode)));
            }

            if (!string.IsNullOrWhiteSpace(filter.City))
            {
                var c = filter.City.Trim();
                query = query.Where(x => (x.City != null && x.City.Equals(c, StringComparison.OrdinalIgnoreCase)) ||
                                         x.Geographies.Any(g => g.City.Equals(c, StringComparison.OrdinalIgnoreCase)));
            }

            if (!string.IsNullOrWhiteSpace(filter.State))
            {
                var s = filter.State.Trim();
                query = query.Where(x => (x.State != null && x.State.Equals(s, StringComparison.OrdinalIgnoreCase)) ||
                                         x.Geographies.Any(g => g.State.Equals(s, StringComparison.OrdinalIgnoreCase)));
            }

            if (filter.GeographyId.HasValue)
            {
                query = query.Where(x => (x.PrimaryGeographyId.HasValue && x.PrimaryGeographyId.Value == filter.GeographyId.Value) ||
                                         x.Geographies.Any(g => g.GeographyId == filter.GeographyId.Value));
            }

            if (filter.MinExperienceMonths.HasValue)
            {
                query = query.Where(x => x.ExperienceMonths >= filter.MinExperienceMonths.Value);
            }

            if (filter.MaxNoticePeriodDays.HasValue)
            {
                query = query.Where(x => x.NoticePeriodDays.HasValue && x.NoticePeriodDays.Value <= filter.MaxNoticePeriodDays.Value);
            }

            if (filter.VerifiedOnly == true)
            {
                query = query.Where(x => x.IsIdentityVerified);
            }

            if (filter.SkillIds != null && filter.SkillIds.Count > 0)
            {
                query = query.Where(x => x.Skills.Any(s => filter.SkillIds.Contains(s.SkillId)));
            }

            if (filter.LanguageCodes != null && filter.LanguageCodes.Count > 0)
            {
                var codes = filter.LanguageCodes.Select(l => l.Trim().ToLowerInvariant()).ToHashSet();
                query = query.Where(x => x.Languages.Any(l => codes.Contains(l.LanguageCode)));
            }

            if (filter.CredentialTypeIds != null && filter.CredentialTypeIds.Count > 0)
            {
                query = query.Where(x => x.Credentials.Any(c => filter.CredentialTypeIds.Contains(c.CredentialTypeId)));
            }
        }

        // 5. Deterministic Sort with unique Id tie-breaker
        var sorted = sort switch
        {
            CandidateSearchSort.Newest => query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).ToList(),
            CandidateSearchSort.Salary => query.OrderByDescending(x => x.ExpectedSalary ?? x.CurrentSalary ?? 0).ThenBy(x => x.Id).ToList(),
            _ => query.OrderByDescending(x => x.ExperienceMonths).ThenBy(x => x.Id).ToList()
        };

        var totalCount = sorted.Count;

        // 6. Apply cursor
        var skip = 0;
        if (afterId.HasValue)
        {
            var idx = sorted.FindIndex(x => x.Id == afterId.Value);
            if (idx >= 0)
            {
                skip = idx + 1;
            }
            else
            {
                return CandidateSearchEngineResult.Failure(CandidateSearchErrorCodes.InvalidCursor, "Cursor position no longer exists in search set.");
            }
        }

        var pagedItems = sorted.Skip(skip).Take(first + 1).ToList();
        var hasNextPage = pagedItems.Count > first;
        if (hasNextPage)
        {
            pagedItems.RemoveAt(first);
        }

        var readModels = pagedItems.Select(x => x.ToReadModel()).ToList();
        var startCursor = readModels.Count > 0 ? EncodeCursor(readModels[0].Id) : null;
        var endCursor = readModels.Count > 0 ? EncodeCursor(readModels[^1].Id) : null;

        var pageInfo = new CandidateSearchPageInfo(
            HasNextPage: hasNextPage,
            HasPreviousPage: skip > 0,
            StartCursor: startCursor,
            EndCursor: endCursor
        );

        return CandidateSearchEngineResult.Success(new CandidateSearchResultPage(readModels, totalCount, pageInfo));
    }

    private static string EncodeCursor(Guid id) =>
        Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"candidate|{id:N}"));
}

