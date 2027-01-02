using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E07;

/// <summary>
/// Denormalized searchable projection for published job postings.
/// Contains indexed scalars for candidate discovery while strictly excluding secrets,
/// recruiter contact numbers, and recruiter identities.
/// </summary>
public sealed class JobSearchProjection
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public Guid OrganisationId { get; private set; }
    public string OrganisationName { get; private set; } = default!;
    public bool IsOrganisationVerified { get; private set; }
    public string? SourceType { get; private set; }
    public bool DirectEmployer { get; private set; }
    public string? OrganisationIndustryCode { get; private set; }
    public string? EmployerSector { get; private set; }
    public string? EmployeeBand { get; private set; }
    public string Title { get; private set; } = default!;
    public string? DescriptionSnippet { get; private set; }
    public Guid? RoleId { get; private set; }
    public string? RoleName { get; private set; }
    public Guid? JobFamilyId { get; private set; }
    public string? JobFamilyName { get; private set; }
    public Guid? WorkContextId { get; private set; }
    public string? WorkContextName { get; private set; }
    public Guid? SpecialisationId { get; private set; }
    public string? SpecialisationName { get; private set; }
    public string? WorkContext { get; private set; }
    public WorkMode WorkMode { get; private set; }
    public EngagementMode EngagementMode { get; private set; }
    public string? ShiftType { get; private set; }
    public int? MinExperienceMonths { get; private set; }
    public int? MaxExperienceMonths { get; private set; }
    public bool FresherFriendly { get; private set; }
    public string? MinEducationLevelCode { get; private set; }
    public string? CourseCode { get; private set; }
    public decimal? MinSalary { get; private set; }
    public decimal? MaxSalary { get; private set; }
    public PayFrequency? PayFrequency { get; private set; }
    public string Currency { get; private set; } = "INR";
    public bool HasBonus { get; private set; }
    public bool HasIncentive { get; private set; }
    public Guid? PrimaryGeographyId { get; private set; }
    public string? PrimaryCity { get; private set; }
    public string? PrimaryState { get; private set; }
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }
    public Urgency Urgency { get; private set; }
    public int? VacancyCount { get; private set; }
    public bool HasImmediateCall { get; private set; }
    public bool HasWhatsAppContact { get; private set; }
    public DraftStatus Status { get; private set; }
    public DateTime? PostedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }
    public DateTime? LastRefreshedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Facet bridges
    public ICollection<JobSearchSkillBridge> Skills { get; private set; } = new List<JobSearchSkillBridge>();
    public ICollection<JobSearchLanguageBridge> Languages { get; private set; } = new List<JobSearchLanguageBridge>();
    public ICollection<JobSearchCredentialBridge> Credentials { get; private set; } = new List<JobSearchCredentialBridge>();
    public ICollection<JobSearchAssetBridge> Assets { get; private set; } = new List<JobSearchAssetBridge>();
    public ICollection<JobSearchBenefitBridge> Benefits { get; private set; } = new List<JobSearchBenefitBridge>();
    public ICollection<JobSearchGeographyBridge> Geographies { get; private set; } = new List<JobSearchGeographyBridge>();

    private JobSearchProjection() { }

    public static JobSearchProjection Create(
        Guid jobPostingId,
        Guid organisationId,
        string organisationName,
        string title,
        EngagementMode engagementMode,
        WorkMode workMode,
        Urgency urgency = Urgency.Normal,
        bool isOrganisationVerified = false,
        bool directEmployer = true,
        string? sourceType = null,
        string? organisationIndustryCode = null,
        string? employerSector = null,
        string? employeeBand = null,
        string? descriptionSnippet = null,
        Guid? roleId = null,
        string? roleName = null,
        Guid? jobFamilyId = null,
        string? jobFamilyName = null,
        Guid? specialisationId = null,
        string? specialisationName = null,
        string? workContext = null,
        Guid? workContextId = null,
        string? workContextName = null,
        string? shiftType = null,
        int? minExperienceMonths = null,
        int? maxExperienceMonths = null,
        bool fresherFriendly = false,
        string? minEducationLevelCode = null,
        string? courseCode = null,
        decimal? minSalary = null,
        decimal? maxSalary = null,
        PayFrequency? payFrequency = null,
        string currency = "INR",
        bool hasBonus = false,
        bool hasIncentive = false,
        Guid? primaryGeographyId = null,
        string? primaryCity = null,
        string? primaryState = null,
        decimal? latitude = null,
        decimal? longitude = null,
        int? vacancyCount = null,
        bool hasImmediateCall = false,
        bool hasWhatsAppContact = false,
        DraftStatus status = DraftStatus.Published,
        DateTime? postedAt = null,
        DateTime? expiresAt = null,
        DateTime? lastRefreshedAt = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(organisationName);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        if (minSalary.HasValue && maxSalary.HasValue && minSalary.Value > maxSalary.Value)
            throw new ArgumentException("MinSalary cannot exceed MaxSalary.");

        if (minExperienceMonths.HasValue && maxExperienceMonths.HasValue && minExperienceMonths.Value > maxExperienceMonths.Value)
            throw new ArgumentException("MinExperienceMonths cannot exceed MaxExperienceMonths.");

        var now = DateTime.UtcNow;
        return new JobSearchProjection
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            OrganisationId = organisationId,
            OrganisationName = organisationName.Trim(),
            IsOrganisationVerified = isOrganisationVerified,
            SourceType = sourceType?.Trim(),
            DirectEmployer = directEmployer,
            OrganisationIndustryCode = organisationIndustryCode?.Trim(),
            EmployerSector = employerSector?.Trim(),
            EmployeeBand = employeeBand?.Trim(),
            Title = title.Trim(),
            DescriptionSnippet = descriptionSnippet?.Trim(),
            RoleId = roleId,
            RoleName = roleName?.Trim(),
            JobFamilyId = jobFamilyId,
            JobFamilyName = jobFamilyName?.Trim(),
            SpecialisationId = specialisationId,
            SpecialisationName = specialisationName?.Trim(),
            WorkContextId = workContextId,
            WorkContextName = workContextName?.Trim(),
            WorkContext = string.IsNullOrWhiteSpace(workContextName) ? workContext?.Trim() : workContextName.Trim(),
            WorkMode = workMode,
            EngagementMode = engagementMode,
            ShiftType = shiftType?.Trim(),
            MinExperienceMonths = minExperienceMonths,
            MaxExperienceMonths = maxExperienceMonths,
            FresherFriendly = fresherFriendly || (minExperienceMonths == 0),
            MinEducationLevelCode = minEducationLevelCode?.Trim(),
            CourseCode = courseCode?.Trim(),
            MinSalary = minSalary,
            MaxSalary = maxSalary,
            PayFrequency = payFrequency,
            Currency = string.IsNullOrWhiteSpace(currency) ? "INR" : currency.Trim().ToUpperInvariant(),
            HasBonus = hasBonus,
            HasIncentive = hasIncentive,
            PrimaryGeographyId = primaryGeographyId,
            PrimaryCity = primaryCity?.Trim(),
            PrimaryState = primaryState?.Trim(),
            Latitude = latitude,
            Longitude = longitude,
            Urgency = urgency,
            VacancyCount = vacancyCount,
            HasImmediateCall = hasImmediateCall,
            HasWhatsAppContact = hasWhatsAppContact,
            Status = status,
            PostedAt = postedAt ?? now,
            ExpiresAt = expiresAt,
            LastRefreshedAt = lastRefreshedAt,
            CreatedAt = now,
            UpdatedAt = null
        };
    }

    public void UpdateStatus(DraftStatus newStatus)
    {
        Status = newStatus;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RefreshPosting()
    {
        LastRefreshedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AddSkill(Guid skillId, string skillName, bool isRequired = false)
    {
        Skills.Add(JobSearchSkillBridge.Create(Id, skillId, skillName, isRequired));
    }

    public void AddLanguage(string languageCode, string languageName, string? minProficiency = null, bool isRequired = false)
    {
        Languages.Add(JobSearchLanguageBridge.Create(Id, languageCode, languageName, minProficiency, isRequired));
    }

    public void AddCredential(Guid credentialTypeId, string credentialTypeName, bool isRequired = false)
    {
        Credentials.Add(JobSearchCredentialBridge.Create(Id, credentialTypeId, credentialTypeName, isRequired));
    }

    public void AddAsset(Guid assetTypeId, string assetTypeName, bool isRequired = false)
    {
        Assets.Add(JobSearchAssetBridge.Create(Id, assetTypeId, assetTypeName, isRequired));
    }

    public void AddBenefit(Guid benefitTypeId, string benefitCode, string benefitName)
    {
        Benefits.Add(JobSearchBenefitBridge.Create(Id, benefitTypeId, benefitCode, benefitName));
    }

    public void AddGeography(Guid geographyId, string city, string state, decimal? latitude = null, decimal? longitude = null, bool isPrimary = false)
    {
        Geographies.Add(JobSearchGeographyBridge.Create(Id, geographyId, city, state, latitude, longitude, isPrimary));
    }

    public JobSearchReadModel ToReadModel() => new(
        Id: Id,
        JobPostingId: JobPostingId,
        OrganisationId: OrganisationId,
        OrganisationName: OrganisationName,
        IsOrganisationVerified: IsOrganisationVerified,
        DirectEmployer: DirectEmployer,
        SourceType: SourceType,
        Title: Title,
        DescriptionSnippet: DescriptionSnippet,
        RoleId: RoleId,
        RoleName: RoleName,
        SpecialisationId: SpecialisationId,
        SpecialisationName: SpecialisationName,
        WorkMode: WorkMode,
        EngagementMode: EngagementMode,
        ShiftType: ShiftType,
        MinExperienceMonths: MinExperienceMonths,
        MaxExperienceMonths: MaxExperienceMonths,
        FresherFriendly: FresherFriendly,
        MinSalary: MinSalary,
        MaxSalary: MaxSalary,
        PayFrequency: PayFrequency,
        Currency: Currency,
        HasBonus: HasBonus,
        HasIncentive: HasIncentive,
        PrimaryGeographyId: PrimaryGeographyId,
        PrimaryCity: PrimaryCity,
        PrimaryState: PrimaryState,
        Urgency: Urgency,
        HasImmediateCall: HasImmediateCall,
        HasWhatsAppContact: HasWhatsAppContact,
        PostedAt: PostedAt,
        CourseCode: CourseCode);
}

public static class JobSearchErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string InvalidFilter = "INVALID_FILTER";
    public const string InvalidCursor = "INVALID_CURSOR";
}

public sealed class JobSearchFacetCounts
{
    public IReadOnlyDictionary<Guid, int> RoleIds { get; init; } = null!;
    public IReadOnlyDictionary<Guid, int> SpecialisationIds { get; init; } = null!;
    public IReadOnlyDictionary<Guid, int> JobFamilyIds { get; init; } = new Dictionary<Guid, int>();
    public IReadOnlyDictionary<Guid, int> WorkContextIds { get; init; } = new Dictionary<Guid, int>();
    public IReadOnlyDictionary<WorkMode, int> WorkModes { get; init; } = null!;
    public IReadOnlyDictionary<EngagementMode, int> EngagementModes { get; init; } = null!;
    public IReadOnlyDictionary<string, int> EducationLevelCounts { get; init; } = null!;
    public IReadOnlyDictionary<string, int> ExperienceBucketCounts { get; init; } = null!;
    public IReadOnlyDictionary<string, int> CourseCodeCounts { get; init; } = null!;
    public IReadOnlyDictionary<Guid, int> LocationIds { get; init; } = new Dictionary<Guid, int>();
    public IReadOnlyDictionary<string, int> ShiftTypes { get; init; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> EmployerSectors { get; init; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> Industries { get; init; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> Languages { get; init; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> Benefits { get; init; } = new Dictionary<string, int>();
}

public sealed record JobSearchFilter(
    string? Query = null,
    IReadOnlyCollection<Guid>? JobFamilyIds = null,
    IReadOnlyCollection<Guid>? RoleIds = null,
    IReadOnlyCollection<Guid>? SpecialisationIds = null,
    IReadOnlyCollection<Guid>? WorkContextIds = null,
    IReadOnlyCollection<WorkMode>? WorkModes = null,
    IReadOnlyCollection<EngagementMode>? EngagementModes = null,
    decimal? MinMonthlySalary = null,
    decimal? MaxMonthlySalary = null,
    int? MaxExperienceMonths = null,
    bool? FresherFriendly = null,
    bool? VerifiedEmployerOnly = null,
    bool? DirectEmployerOnly = null,
    IReadOnlyCollection<Guid>? GeographyIds = null,
    IReadOnlyCollection<Urgency>? Urgencies = null,
    IReadOnlyCollection<string>? ShiftTypes = null,
    bool? HasImmediateCall = null,
    bool? HasWhatsAppContact = null,
    DateTime? PostedAfterUtc = null,
    IReadOnlyCollection<Guid>? SkillIds = null,
    IReadOnlyCollection<string>? LanguageCodes = null,
    IReadOnlyCollection<Guid>? CredentialTypeIds = null,
    IReadOnlyCollection<Guid>? AssetTypeIds = null,
    IReadOnlyCollection<string>? BenefitCodes = null,
    IReadOnlyCollection<string>? OrganisationIndustryCodes = null,
    IReadOnlyCollection<string>? EmployerSectors = null,
    IReadOnlyCollection<string>? EmployeeBands = null,
    IReadOnlyCollection<string>? SourceTypes = null,
    decimal? Latitude = null,
    decimal? Longitude = null,
    decimal? RadiusKm = null
);

public enum JobSearchSort
{
    Relevance,
    Newest,
    Salary,
    Nearest,
    Distance
}

public sealed record JobSearchPageInfo(
    bool HasNextPage,
    bool HasPreviousPage,
    string? StartCursor,
    string? EndCursor
);

public sealed record JobSearchResultEdge(string Cursor, JobSearchReadModel Node);

public sealed record JobSearchResultPage(
    IReadOnlyList<JobSearchReadModel> Items,
    int TotalCount,
    JobSearchPageInfo PageInfo,
    JobSearchFacetCounts? FacetCounts = null,
    IReadOnlyList<JobSearchResultEdge>? Edges = null
);

public sealed record JobSearchReadModel(
    Guid Id,
    Guid JobPostingId,
    Guid OrganisationId,
    string OrganisationName,
    bool IsOrganisationVerified,
    bool DirectEmployer,
    string? SourceType,
    string Title,
    string? DescriptionSnippet,
    Guid? RoleId,
    string? RoleName,
    Guid? SpecialisationId,
    string? SpecialisationName,
    WorkMode WorkMode,
    EngagementMode EngagementMode,
    string? ShiftType,
    int? MinExperienceMonths,
    int? MaxExperienceMonths,
    bool FresherFriendly,
    decimal? MinSalary,
    decimal? MaxSalary,
    PayFrequency? PayFrequency,
    string Currency,
    bool HasBonus,
    bool HasIncentive,
    Guid? PrimaryGeographyId,
    string? PrimaryCity,
    string? PrimaryState,
    Urgency Urgency,
    bool HasImmediateCall,
    bool HasWhatsAppContact,
    DateTime? PostedAt,
    string? CourseCode
);

public sealed class JobSearchEngineResult
{
    public bool IsSuccess { get; }
    public JobSearchResultPage? Value { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }

    private JobSearchEngineResult(bool isSuccess, JobSearchResultPage? value, string? errorCode, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    public static JobSearchEngineResult Success(JobSearchResultPage page) => new(true, page, null, null);
    public static JobSearchEngineResult Failure(string errorCode, string errorMessage) => new(false, null, errorCode, errorMessage);
}

/// <summary>
/// Query evaluator for JobSearchProjection entities with deterministic tie-breaker sorting,
/// stable cursor encoding/decoding, and canonical machine-readable error handling.
/// </summary>
public static class JobSearchQueryEngine
{
    public static JobSearchEngineResult Execute(
        IEnumerable<JobSearchProjection> source,
        JobSearchFilter? filter,
        int first = 20,
        string? after = null,
        JobSearchSort sort = JobSearchSort.Newest)
    {
        System.Console.WriteLine("!!! UNIQUE_DEBUG_STRING_12345 !!!");
        System.Console.WriteLine($"DEBUG: Execute called with sort={sort}");
        if (first <= 0) first = 20;

        // 1. Validate filter
        if (filter != null)
        {
            if (filter.MinMonthlySalary.HasValue && filter.MaxMonthlySalary.HasValue && 
                filter.MinMonthlySalary.Value > filter.MaxMonthlySalary.Value)
            {
                return JobSearchEngineResult.Failure(JobSearchErrorCodes.InvalidFilter, "Minimum salary cannot exceed maximum salary.");
            }

            if (filter.MaxExperienceMonths.HasValue && filter.MaxExperienceMonths.Value < 0)
            {
                return JobSearchEngineResult.Failure(JobSearchErrorCodes.InvalidFilter, "Experience filter cannot be negative.");
            }

            // Validate geography filters: if Latitude or Longitude is provided, both must be provided
            if ((filter.Latitude.HasValue && !filter.Longitude.HasValue) || 
                (!filter.Latitude.HasValue && filter.Longitude.HasValue))
            {
                return JobSearchEngineResult.Failure(JobSearchErrorCodes.InvalidFilter, "Latitude and Longitude must both be provided.");
            }

            // If radius is provided, latitude and longitude must be provided
            if (filter.RadiusKm.HasValue && (!filter.Latitude.HasValue || !filter.Longitude.HasValue))
            {
                return JobSearchEngineResult.Failure(JobSearchErrorCodes.InvalidFilter, "Latitude and Longitude must both be provided for radius filtering.");
            }

            if (filter.RadiusKm.HasValue && filter.RadiusKm.Value < 0)
            {
                return JobSearchEngineResult.Failure(JobSearchErrorCodes.InvalidFilter, "Radius cannot be negative.");
            }
        }



        // 2. Parse cursor if provided
        Guid? afterId = null;
        if (!string.IsNullOrWhiteSpace(after))
        {
            try
            {
                var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(after));
                var parts = decoded.Split('|');
                if (parts.Length != 2 || !Guid.TryParse(parts[1], out var parsedId))
                {
                    return JobSearchEngineResult.Failure(JobSearchErrorCodes.InvalidCursor, "Malformed pagination cursor.");
                }
                afterId = parsedId;
            }
            catch
            {
                return JobSearchEngineResult.Failure(JobSearchErrorCodes.InvalidCursor, "Invalid cursor encoding.");
            }
        }

        // 3. Base published predicate
        var query = source.Where(x => x.Status == DraftStatus.Published);

        // 4. Apply filter predicates
        if (filter != null)
        {
            if (!string.IsNullOrWhiteSpace(filter.Query))
            {
                var q = filter.Query.Trim();
                query = query.Where(x => 
                    x.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || 
                    (x.RoleName != null && x.RoleName.Contains(q, StringComparison.OrdinalIgnoreCase)) || 
                    (x.OrganisationName.Contains(q, StringComparison.OrdinalIgnoreCase)));
            }

            if (filter.RoleIds != null && filter.RoleIds.Count > 0)
                query = query.Where(x => x.RoleId.HasValue && filter.RoleIds.Contains(x.RoleId.Value));

            if (filter.SpecialisationIds != null && filter.SpecialisationIds.Count > 0)
                query = query.Where(x => x.SpecialisationId.HasValue && filter.SpecialisationIds.Contains(x.SpecialisationId.Value));
            if (filter.JobFamilyIds != null && filter.JobFamilyIds.Count > 0)
                query = query.Where(x => x.JobFamilyId.HasValue && filter.JobFamilyIds.Contains(x.JobFamilyId.Value));
            if (filter.WorkContextIds != null && filter.WorkContextIds.Count > 0)
                query = query.Where(x => x.WorkContextId.HasValue && filter.WorkContextIds.Contains(x.WorkContextId.Value));

            if (filter.WorkModes != null && filter.WorkModes.Count > 0)
                query = query.Where(x => filter.WorkModes.Contains(x.WorkMode));

            if (filter.EngagementModes != null && filter.EngagementModes.Count > 0)
                query = query.Where(x => filter.EngagementModes.Contains(x.EngagementMode));

            if (filter.MinMonthlySalary.HasValue)
                query = query.Where(x => (x.MaxSalary ?? x.MinSalary ?? 0) >= filter.MinMonthlySalary.Value);

            if (filter.MaxMonthlySalary.HasValue)
                query = query.Where(x => (x.MinSalary ?? 0) <= filter.MaxMonthlySalary.Value);

            if (filter.MaxExperienceMonths.HasValue)
                query = query.Where(x => (x.MinExperienceMonths ?? 0) <= filter.MaxExperienceMonths.Value);

            if (filter.FresherFriendly == true)
                query = query.Where(x => x.FresherFriendly);

            if (filter.VerifiedEmployerOnly == true)
                query = query.Where(x => x.IsOrganisationVerified);

            if (filter.DirectEmployerOnly == true)
                query = query.Where(x => x.DirectEmployer);

            if (filter.GeographyIds != null && filter.GeographyIds.Count > 0)
                query = query.Where(x => (x.PrimaryGeographyId.HasValue && filter.GeographyIds.Contains(x.PrimaryGeographyId.Value)) || 
                                     x.Geographies.Any(g => filter.GeographyIds.Contains(g.GeographyId)));

            // Geography radius filtering - use latitude/longitude/radius if provided
            if (filter.Latitude.HasValue && filter.Longitude.HasValue)
            {
                System.Console.WriteLine($"DEBUG: Filter lat={filter.Latitude.Value}, lon={filter.Longitude.Value}, radius={(filter.RadiusKm.HasValue ? filter.RadiusKm.Value.ToString() : "infinity")}");
                // For now, we'll do in-memory filtering and sorting since we don't have SQL geography support in this projection engine
                // In a real implementation with direct database access, we would use SQL geography types for indexed prefilter and distance calculation
                // But since this is operating on IEnumerable<JobSearchProjection>, we'll do the calculation here
                query = query.Where(x => 
                {
                    if (!x.Latitude.HasValue || !x.Longitude.HasValue)
                    {
                        return false;
                    }
                    double dist = CalculateDistance((double)filter.Latitude.Value, (double)filter.Longitude.Value, (double)x.Latitude.Value, (double)x.Longitude.Value);
                    System.Console.WriteLine($"DEBUG: Job {x.Id} lat={x.Latitude.Value}, lon={x.Longitude.Value}, dist={dist}");
                    return dist <= (filter.RadiusKm.HasValue ? (double)filter.RadiusKm.Value : double.MaxValue);
                });
            }

            if (filter.Urgencies != null && filter.Urgencies.Count > 0)
                query = query.Where(x => filter.Urgencies.Contains(x.Urgency));

            if (filter.HasImmediateCall == true)
                query = query.Where(x => x.HasImmediateCall);

            if (filter.HasWhatsAppContact == true)
                query = query.Where(x => x.HasWhatsAppContact);

            if (filter.SkillIds != null && filter.SkillIds.Count > 0)
                query = query.Where(x => x.Skills.Any(s => filter.SkillIds.Contains(s.SkillId)));

            if (filter.LanguageCodes != null && filter.LanguageCodes.Count > 0)
                query = query.Where(x => x.Languages.Any(l => filter.LanguageCodes.Contains(l.LanguageCode)));

            if (filter.CredentialTypeIds != null && filter.CredentialTypeIds.Count > 0)
                query = query.Where(x => x.Credentials.Any(c => filter.CredentialTypeIds.Contains(c.CredentialTypeId)));

            if (filter.AssetTypeIds != null && filter.AssetTypeIds.Count > 0)
                query = query.Where(x => x.Assets.Any(a => filter.AssetTypeIds.Contains(a.AssetTypeId)));

            if (filter.BenefitCodes != null && filter.BenefitCodes.Count > 0)
                query = query.Where(x => x.Benefits.Any(b => filter.BenefitCodes.Contains(b.BenefitCode)));
            if (filter.OrganisationIndustryCodes != null && filter.OrganisationIndustryCodes.Count > 0)
                query = query.Where(x => x.OrganisationIndustryCode != null && filter.OrganisationIndustryCodes.Contains(x.OrganisationIndustryCode));
            if (filter.EmployerSectors != null && filter.EmployerSectors.Count > 0)
                query = query.Where(x => x.EmployerSector != null && filter.EmployerSectors.Contains(x.EmployerSector));
            if (filter.EmployeeBands != null && filter.EmployeeBands.Count > 0)
                query = query.Where(x => x.EmployeeBand != null && filter.EmployeeBands.Contains(x.EmployeeBand));
            if (filter.SourceTypes != null && filter.SourceTypes.Count > 0)
                query = query.Where(x => x.SourceType != null && filter.SourceTypes.Contains(x.SourceType));
        }

        var filtered = query.ToList();

        // Compute facet counts
        var facetCounts = new JobSearchFacetCounts
        {
            RoleIds = filtered.Where(x => x.RoleId.HasValue)
                              .Select(x => x.RoleId!.Value)
                              .GroupBy(id => id)
                              .ToDictionary(g => g.Key, g => g.Count()),
            SpecialisationIds = filtered.Where(x => x.SpecialisationId.HasValue)
                                        .Select(x => x.SpecialisationId!.Value)
                                        .GroupBy(id => id)
                                        .ToDictionary(g => g.Key, g => g.Count()),
            JobFamilyIds = filtered.Where(x => x.JobFamilyId.HasValue)
                                  .Select(x => x.JobFamilyId!.Value)
                                  .GroupBy(id => id)
                                  .ToDictionary(g => g.Key, g => g.Count()),
            WorkContextIds = filtered.Where(x => x.WorkContextId.HasValue)
                                    .Select(x => x.WorkContextId!.Value)
                                    .GroupBy(id => id)
                                    .ToDictionary(g => g.Key, g => g.Count()),
            WorkModes = filtered.GroupBy(x => x.WorkMode)
                                .ToDictionary(g => g.Key, g => g.Count()),
            EngagementModes = filtered.GroupBy(x => x.EngagementMode)
                                      .ToDictionary(g => g.Key, g => g.Count()),
            EducationLevelCounts = filtered.Where(x => x.MinEducationLevelCode != null)
                                           .GroupBy(x => x.MinEducationLevelCode!)
                                           .ToDictionary(g => g.Key, g => g.Count()),
            ExperienceBucketCounts = filtered.GroupBy(x => 
                                                    x.FresherFriendly ? "FRESHER" : 
                                                    x.MaxExperienceMonths.HasValue ? 
                                                        x.MaxExperienceMonths.Value switch
                                                        {
                                                            <= 12 => "0-1",
                                                            <= 36 => "1-3", 
                                                            <= 60 => "3-5",
                                                            _ => "5+"
                                                        } : 
                                                        "5+"
                                                )
                                           .ToDictionary(g => g.Key, g => g.Count()),
            CourseCodeCounts = filtered.Where(x => x.CourseCode != null)
                                       .GroupBy(x => x.CourseCode!)
                                       .ToDictionary(g => g.Key, g => g.Count())
        };

        var effectiveSort = sort;
        if (sort == JobSearchSort.Relevance && filter != null && filter.Latitude.HasValue && filter.Longitude.HasValue)
        {
            effectiveSort = JobSearchSort.Nearest;
        }

        // 5. Deterministic sorting with Id tie-breaker
        IOrderedEnumerable<JobSearchProjection> ordered;
        if (effectiveSort == JobSearchSort.Newest)
        {
            ordered = query.OrderByDescending(x => x.PostedAt ?? x.CreatedAt).ThenBy(x => x.Id);
            System.Console.WriteLine("DEBUG: Newest sort");
        }
        else if (effectiveSort == JobSearchSort.Salary)
        {
            ordered = query.OrderByDescending(x => x.MaxSalary ?? x.MinSalary ?? 0).ThenBy(x => x.Id);
            System.Console.WriteLine("DEBUG: Salary sort");
        }
        else if (effectiveSort == JobSearchSort.Relevance)
        {
            System.Console.WriteLine($"DEBUG: Relevance sort. Urgency values: {string.Join(", ", query.Select(x => x.Urgency))}");
            ordered = query.OrderByDescending(x => x.Urgency).ThenByDescending(x => x.PostedAt ?? x.CreatedAt).ThenBy(x => x.Id);
            System.Console.WriteLine("DEBUG: Relevance sort");
        }
        else if (effectiveSort == JobSearchSort.Nearest)
        {
            if (filter != null && filter.Latitude.HasValue && filter.Longitude.HasValue)
            {
                ordered = query.OrderBy(x => CalculateDistance((double)filter.Latitude.Value, (double)filter.Longitude.Value, (double)x.Latitude!.Value, (double)x.Longitude!.Value))
                          .ThenBy(x => x.Id);
                System.Console.WriteLine("DEBUG: Nearest sort with distance");
            }
            else
            {
                System.Console.WriteLine("DEBUG: Nearest sort falling back to relevance - Urgency then PostedAt");
                ordered = query.OrderByDescending(x => x.Urgency).ThenByDescending(x => x.PostedAt ?? x.CreatedAt).ThenBy(x => x.Id);
            }
        }
        else if (effectiveSort == JobSearchSort.Distance)
        {
            // Distance sort without coordinates falls back to relevance sort
            if (filter != null && filter.Latitude.HasValue && filter.Longitude.HasValue)
            {
                ordered = query.OrderBy(x => CalculateDistance((double)filter.Latitude.Value, (double)filter.Longitude.Value, (double)x.Latitude!.Value, (double)x.Longitude!.Value))
                              .ThenBy(x => x.Id);
                System.Console.WriteLine("DEBUG: Distance sort with coordinates");
            }
            else
            {
                ordered = query.OrderByDescending(x => x.Urgency).ThenByDescending(x => x.PostedAt ?? x.CreatedAt).ThenBy(x => x.Id);
                System.Console.WriteLine("DEBUG: Distance sort falling back to relevance (no coordinates)");
            }
        }
        else
        {
            ordered = query.OrderByDescending(x => x.PostedAt ?? x.CreatedAt).ThenBy(x => x.Id);
            System.Console.WriteLine("DEBUG: Default sort (Newest)");
        }

        var allFiltered = ordered.ToList();
        var totalCount = allFiltered.Count;

        // 6. Cursor pagination
        var startIndex = 0;
        if (afterId.HasValue)
        {
            var idx = allFiltered.FindIndex(x => x.Id == afterId.Value);
            if (idx >= 0)
            {
                startIndex = idx + 1;
            }
            else
            {
                return JobSearchEngineResult.Failure(JobSearchErrorCodes.InvalidCursor, "Cursor references a record no longer present in results.");
            }
        }

        var pagedItems = allFiltered.Skip(startIndex).Take(first).ToList();
        var hasNextPage = (startIndex + pagedItems.Count) < totalCount;
        var hasPreviousPage = startIndex > 0;

        string? startCursor = pagedItems.Count > 0 ? EncodeCursor(sort, pagedItems[0]) : null;
        string? endCursor = pagedItems.Count > 0 ? EncodeCursor(sort, pagedItems[^1]) : null;

        var readModels = pagedItems.Select(x => x.ToReadModel()).ToList();
        var page = new JobSearchResultPage(
            readModels,
            totalCount,
            new JobSearchPageInfo(hasNextPage, hasPreviousPage, startCursor, endCursor),
            facetCounts
        );

        return JobSearchEngineResult.Success(page);
    }

    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        // Haversine formula to calculate distance between two points on Earth
        // Returns distance in kilometers
        var R = 6371.0; // Earth radius in kilometers
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180.0;
    }

    private static string EncodeCursor(JobSearchSort sort, JobSearchProjection item)
    {
        var sortVal = sort switch
        {
            JobSearchSort.Salary => (item.MaxSalary ?? item.MinSalary ?? 0).ToString("F2"),
            JobSearchSort.Relevance => $"{(int)item.Urgency}_{item.PostedAt?.Ticks ?? 0}",
            _ => (item.PostedAt ?? item.CreatedAt).Ticks.ToString()
        };
        var raw = $"{sortVal}|{item.Id:N}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
    }
}
