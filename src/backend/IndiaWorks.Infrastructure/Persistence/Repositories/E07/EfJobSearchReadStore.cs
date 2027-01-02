using System.Linq.Expressions;
using System.Globalization;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E07;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E07;

public sealed class EfJobSearchReadStore(AppDbContext db) : IJobSearchReadStore
{
    private const double Radians = Math.PI / 180;
    private const double EarthRadiusKm = 6371;

    public async Task<JobSearchEngineResult> SearchAsync(JobSearchCriteria criteria, DateTime nowUtc, CancellationToken ct)
    {
        var query = Filter(criteria, nowUtc);
        var total = await query.CountAsync(ct);
        var near = criteria.Latitude.HasValue && criteria.Longitude.HasValue;
        var effective = criteria.Sort == JobSort.Relevance && near ? JobSort.Nearest : criteria.Sort;
        if (effective is JobSort.Distance or JobSort.Nearest && !near) effective = JobSort.Relevance;
        var lat = (double)criteria.Latitude.GetValueOrDefault() * Radians;
        var lon = (double)criteria.Longitude.GetValueOrDefault() * Radians;
        var originCos = Math.Cos(lat);

        var ranked = query.Select(job => new
        {
            Job = job,
            U = job.Urgency == Urgency.Urgent ? 2 : job.Urgency == Urgency.High ? 1 : 0,
            Posted = job.PostedAt ?? job.CreatedAt,
            Pay = job.PayFrequency == PayFrequency.Monthly && job.Currency == nameof(CurrencyCode.INR)
                && (job.MaxSalary ?? job.MinSalary) >= 0m
                ? (job.MaxSalary ?? job.MinSalary)!.Value
                : -1m,
            Distance = near
                ? Math.Pow(Math.Sin(((double)job.Latitude!.Value * Radians - lat) / 2), 2) +
                  originCos * Math.Cos((double)job.Latitude.Value * Radians) *
                  Math.Pow(Math.Sin(((double)job.Longitude!.Value * Radians - lon) / 2), 2)
                : 0d
        });

        if (criteria.Cursor is { } cursor)
        {
            var hasKeyset = cursor.PrimarySortValue?.StartsWith("job:", StringComparison.Ordinal) == true;
            var anchor = await ranked.SingleOrDefaultAsync(row => hasKeyset
                ? row.Job.JobPostingId == cursor.Id
                : row.Job.Id == cursor.Id, ct);
            if (anchor is null)
                return JobSearchEngineResult.Failure(JobSearchErrorCodes.InvalidCursor,
                    "Cursor references a posting that is no longer in these results.");

            var id = anchor.Job.JobPostingId;
            var boundary = new SortBoundary(anchor.U, anchor.Posted.Ticks, anchor.Pay, anchor.Distance);
            if (hasKeyset && !SortBoundary.TryRead(cursor.PrimarySortValue!, effective, out boundary))
                return JobSearchEngineResult.Failure(JobSearchErrorCodes.InvalidCursor, "Invalid cursor sort values.");

            var posted = new DateTime(boundary.PostedTicks, DateTimeKind.Utc);
            ranked = effective switch
            {
                JobSort.SalaryHighToLow => ranked.Where(row => row.Pay < boundary.Pay ||
                    (row.Pay == boundary.Pay && row.Job.JobPostingId.CompareTo(id) > 0)),
                JobSort.Distance or JobSort.Nearest => ranked.Where(row => row.Distance > boundary.Distance ||
                    (row.Distance == boundary.Distance && row.Job.JobPostingId.CompareTo(id) > 0)),
                JobSort.Newest => ranked.Where(row => row.Posted < posted ||
                    (row.Posted == posted && row.Job.JobPostingId.CompareTo(id) > 0)),
                _ => ranked.Where(row => row.U < boundary.Urgency || (row.U == boundary.Urgency &&
                    (row.Posted < posted || (row.Posted == posted && row.Job.JobPostingId.CompareTo(id) > 0))))
            };
        }

        var ordered = effective switch
        {
            JobSort.SalaryHighToLow => ranked.OrderByDescending(row => row.Pay),
            JobSort.Distance or JobSort.Nearest => ranked.OrderBy(row => row.Distance),
            JobSort.Newest => ranked.OrderByDescending(row => row.Posted),
            _ => ranked.OrderByDescending(row => row.U).ThenByDescending(row => row.Posted)
        };
        var page = await ordered.ThenBy(row => row.Job.JobPostingId).Take(criteria.PageSize + 1).ToListAsync(ct);
        var edges = page.Take(criteria.PageSize).Select(row => new JobSearchResultEdge(
            new JobSearchCursor(criteria.Sort, new SortBoundary(row.U, row.Posted.Ticks, row.Pay, row.Distance).Encode(effective),
                row.Job.JobPostingId).Encode(), row.Job.ToReadModel())).ToArray();
        return JobSearchEngineResult.Success(new JobSearchResultPage(edges.Select(edge => edge.Node).ToArray(), total,
            new JobSearchPageInfo(page.Count > criteria.PageSize, criteria.Cursor is not null,
                edges.FirstOrDefault()?.Cursor, edges.LastOrDefault()?.Cursor), Edges: edges));
    }

    public async Task<JobSearchFacetCounts> FacetsAsync(JobSearchCriteria c, DateTime nowUtc, CancellationToken ct)
    {
        var locations = Filter(c, nowUtc, Facet.Location);
        var locationKeys = locations.SelectMany(job => job.Geographies.Select(geo => new { job.Id, Key = geo.GeographyId }))
            .Union(locations.Where(job => job.PrimaryGeographyId.HasValue)
                .Select(job => new { job.Id, Key = job.PrimaryGeographyId!.Value }));
        var languages = Filter(c, nowUtc, Facet.Language)
            .SelectMany(job => job.Languages.Select(language => new { job.Id, Key = language.LanguageCode })).Distinct();
        var benefits = Filter(c, nowUtc, Facet.Benefit)
            .SelectMany(job => job.Benefits.Select(benefit => new { job.Id, Key = benefit.BenefitCode })).Distinct();
        return new JobSearchFacetCounts
        {
            RoleIds = await Counts(Filter(c, nowUtc, Facet.Role).Where(job => job.RoleId.HasValue), job => job.RoleId!.Value, ct),
            SpecialisationIds = await Counts(Filter(c, nowUtc, Facet.Specialisation).Where(job => job.SpecialisationId.HasValue), job => job.SpecialisationId!.Value, ct),
            JobFamilyIds = await Counts(Filter(c, nowUtc, Facet.JobFamily).Where(job => job.JobFamilyId.HasValue), job => job.JobFamilyId!.Value, ct),
            WorkContextIds = await Counts(Filter(c, nowUtc, Facet.WorkContext).Where(job => job.WorkContextId.HasValue), job => job.WorkContextId!.Value, ct),
            WorkModes = await Counts(Filter(c, nowUtc, Facet.WorkMode), job => job.WorkMode, ct),
            EngagementModes = await Counts(Filter(c, nowUtc, Facet.Engagement), job => job.EngagementMode, ct),
            EducationLevelCounts = await Counts(Filter(c, nowUtc, Facet.Education).Where(job => job.MinEducationLevelCode != null), job => job.MinEducationLevelCode!, ct),
            CourseCodeCounts = await Counts(Filter(c, nowUtc, Facet.Course).Where(job => job.CourseCode != null), job => job.CourseCode!, ct),
            ExperienceBucketCounts = await Counts(Filter(c, nowUtc, Facet.Experience).Where(job => job.FresherFriendly || job.MaxExperienceMonths != null),
                job => job.FresherFriendly ? "FRESHER" : job.MaxExperienceMonths <= 12 ? "0-1" :
                    job.MaxExperienceMonths <= 36 ? "1-3" : job.MaxExperienceMonths <= 60 ? "3-5" : "5+", ct),
            LocationIds = await Counts(locationKeys, row => row.Key, ct),
            ShiftTypes = await Counts(Filter(c, nowUtc, Facet.Shift).Where(job => job.ShiftType != null), job => job.ShiftType!, ct),
            EmployerSectors = await Counts(Filter(c, nowUtc, Facet.Sector).Where(job => job.EmployerSector != null), job => job.EmployerSector!, ct),
            Industries = await Counts(Filter(c, nowUtc, Facet.Industry).Where(job => job.OrganisationIndustryCode != null), job => job.OrganisationIndustryCode!, ct),
            Languages = await Counts(languages, row => row.Key, ct),
            Benefits = await Counts(benefits, row => row.Key, ct)
        };
    }

    private IQueryable<JobSearchProjection> Filter(JobSearchCriteria c, DateTime now, Facet? exclude = null)
    {
        var jobs = db.JobSearchProjections.AsNoTracking().Where(row => row.Status == DraftStatus.Published &&
            db.JobPostings.Any(job => job.Id == row.JobPostingId && job.Status == DraftStatus.Published &&
                (job.ExpiresAt == null || job.ExpiresAt > now)));

        if (c.Query is { } query)
        {
            var term = query.ToUpperInvariant();
            jobs = jobs.Where(x => x.Title.ToUpper().Contains(term) || x.OrganisationName.ToUpper().Contains(term) ||
                (x.RoleName != null && x.RoleName.ToUpper().Contains(term)));
        }
        if (exclude != Facet.JobFamily && c.JobFamilyIds is { Count: > 0 } families) jobs = jobs.Where(x => x.JobFamilyId.HasValue && families.Contains(x.JobFamilyId.Value));
        if (exclude != Facet.WorkContext && c.WorkContextIds is { Count: > 0 } workContexts) jobs = jobs.Where(x => x.WorkContextId.HasValue && workContexts.Contains(x.WorkContextId.Value));
        if (exclude != Facet.Role && c.RoleIds is { Count: > 0 } roles) jobs = jobs.Where(x => x.RoleId.HasValue && roles.Contains(x.RoleId.Value));
        if (exclude != Facet.Specialisation && c.SpecialisationIds is { Count: > 0 } specs) jobs = jobs.Where(x => x.SpecialisationId.HasValue && specs.Contains(x.SpecialisationId.Value));
        if (exclude != Facet.WorkMode && c.WorkModes is { Count: > 0 } modes) jobs = jobs.Where(x => modes.Contains(x.WorkMode));
        if (exclude != Facet.Engagement && c.EngagementModes is { Count: > 0 } engagements) jobs = jobs.Where(x => engagements.Contains(x.EngagementMode));
        if (exclude != Facet.Education && c.EducationLevelCodes is { Count: > 0 } education) jobs = jobs.Where(x => x.MinEducationLevelCode != null && education.Contains(x.MinEducationLevelCode));
        if (exclude != Facet.Course && c.CourseCodes is { Count: > 0 } courses) jobs = jobs.Where(x => x.CourseCode != null && courses.Contains(x.CourseCode));
        if (exclude != Facet.Experience)
        {
            if (c.MinExperienceMonths is { } minExp) jobs = jobs.Where(x => (x.MaxExperienceMonths ?? x.MinExperienceMonths ?? 0) >= minExp);
            if (c.MaxExperienceMonths is { } maxExp) jobs = jobs.Where(x => (x.MinExperienceMonths ?? 0) <= maxExp);
            if (c.FresherFriendly is { } fresher) jobs = jobs.Where(x => x.FresherFriendly == fresher);
        }
        if (c.MonthlyMinSalary.HasValue || c.MonthlyMaxSalary.HasValue)
            jobs = jobs.Where(x => x.PayFrequency == PayFrequency.Monthly && x.Currency == nameof(CurrencyCode.INR));
        if (c.MonthlyMinSalary is { } minSalary) jobs = jobs.Where(x => (x.MaxSalary ?? x.MinSalary) >= minSalary);
        if (c.MonthlyMaxSalary is { } maxSalary) jobs = jobs.Where(x => (x.MinSalary ?? x.MaxSalary) <= maxSalary);
        if (c.PayFrequencies is { Count: > 0 } frequencies) jobs = jobs.Where(x => x.PayFrequency.HasValue && frequencies.Contains(x.PayFrequency.Value));
        if (c.IncludeIncentive is { } incentive) jobs = jobs.Where(x => x.HasIncentive == incentive);
        if (c.BonusOffered is { } bonus) jobs = jobs.Where(x => x.HasBonus == bonus);
        if (c.VerifiedEmployerOnly) jobs = jobs.Where(x => x.IsOrganisationVerified);
        if (c.DirectEmployerOnly) jobs = jobs.Where(x => x.DirectEmployer);
        if (c.HasImmediateCall is { } call) jobs = jobs.Where(x => x.HasImmediateCall == call);
        if (c.HasWhatsAppContact is { } whatsapp) jobs = jobs.Where(x => x.HasWhatsAppContact == whatsapp);
        if (c.PostedAfterUtc is { } posted) jobs = jobs.Where(x => (x.PostedAt ?? x.CreatedAt) >= posted);
        if (c.HiringUrgencies is { Count: > 0 } urgencies) jobs = jobs.Where(x => urgencies.Contains(x.Urgency));
        if (exclude != Facet.Shift && c.ShiftTypes is { Count: > 0 } shifts) jobs = jobs.Where(x => x.ShiftType != null && shifts.Contains(x.ShiftType));
        if (exclude != Facet.Industry && c.OrganisationIndustryCodes is { Count: > 0 } industries) jobs = jobs.Where(x => x.OrganisationIndustryCode != null && industries.Contains(x.OrganisationIndustryCode));
        if (exclude != Facet.Sector && c.EmployerSectors is { Count: > 0 } sectors) jobs = jobs.Where(x => x.EmployerSector != null && sectors.Contains(x.EmployerSector));
        if (c.EmployeeBands is { Count: > 0 } bands) jobs = jobs.Where(x => x.EmployeeBand != null && bands.Contains(x.EmployeeBand));
        if (c.SourceTypes is { Count: > 0 } types) jobs = jobs.Where(x => x.SourceType != null && types.Contains(x.SourceType));
        if (c.SkillIds is { Count: > 0 } skills) jobs = jobs.Where(x => x.Skills.Any(skill => skills.Contains(skill.SkillId)));
        if (exclude != Facet.Language && c.LanguageCodes is { Count: > 0 } languages) jobs = jobs.Where(x => x.Languages.Any(language => languages.Contains(language.LanguageCode)));
        if (c.CredentialTypeIds is { Count: > 0 } credentials) jobs = jobs.Where(x => x.Credentials.Any(credential => credentials.Contains(credential.CredentialTypeId)));
        if (c.AssetTypeIds is { Count: > 0 } assets) jobs = jobs.Where(x => x.Assets.Any(asset => assets.Contains(asset.AssetTypeId)));
        if (exclude != Facet.Benefit)
        {
            if (c.BenefitCodes is { Count: > 0 } benefits) jobs = jobs.Where(x => x.Benefits.Any(benefit => benefits.Contains(benefit.BenefitCode)));
            if (c.BenefitTypeIds is { Count: > 0 } ids) jobs = jobs.Where(x => x.Benefits.Any(benefit => ids.Contains(benefit.BenefitTypeId)));
        }
        if (exclude != Facet.Location && c.GeographyIds is { Count: > 0 } geographyIds)
            jobs = jobs.Where(x => (x.PrimaryGeographyId.HasValue && geographyIds.Contains(x.PrimaryGeographyId.Value)) ||
                x.Geographies.Any(location => geographyIds.Contains(location.GeographyId)));
        if (c.Latitude is { } latitude && c.Longitude is { } longitude)
        {
            jobs = jobs.Where(x => x.Latitude.HasValue && x.Longitude.HasValue);
            if (c.RadiusKm is { } radius && (double)radius < Math.PI * EarthRadiusKm)
            {
                var lat = (double)latitude * Radians;
                var lon = (double)longitude * Radians;
                var originCos = Math.Cos(lat);
                var limit = Math.Pow(Math.Sin((double)radius / (2 * EarthRadiusKm)), 2);
                jobs = jobs.Where(x => Math.Pow(Math.Sin(((double)x.Latitude!.Value * Radians - lat) / 2), 2) +
                    originCos * Math.Cos((double)x.Latitude.Value * Radians) *
                    Math.Pow(Math.Sin(((double)x.Longitude!.Value * Radians - lon) / 2), 2) <= limit);
            }
        }
        return jobs;
    }

    private static Task<Dictionary<TKey, int>> Counts<T, TKey>(IQueryable<T> rows,
        Expression<Func<T, TKey>> key, CancellationToken ct) where TKey : notnull =>
        rows.GroupBy(key).Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(bucket => bucket.Key, bucket => bucket.Count, ct);

    private enum Facet { Role, Specialisation, JobFamily, WorkContext, WorkMode, Engagement, Education, Experience, Course, Location, Shift, Sector, Industry, Language, Benefit }

    private readonly record struct SortBoundary(int Urgency, long PostedTicks, decimal Pay, double Distance)
    {
        public string Encode(JobSort sort) => FormattableString.Invariant($"job:{sort}:{Urgency}:{PostedTicks}:{Pay}:{Distance:R}");

        public static bool TryRead(string value, JobSort expectedSort, out SortBoundary boundary)
        {
            boundary = default;
            var parts = value.Split(':');
            if (parts.Length != 6 || parts[1] != expectedSort.ToString() ||
                !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var urgency) || urgency > 2 ||
                !long.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) || ticks > DateTime.MaxValue.Ticks ||
                !decimal.TryParse(parts[4], NumberStyles.Number, CultureInfo.InvariantCulture, out var pay) ||
                !double.TryParse(parts[5], NumberStyles.Float, CultureInfo.InvariantCulture, out var distance) || !double.IsFinite(distance))
                return false;

            boundary = new SortBoundary(urgency, ticks, pay, distance);
            return true;
        }
    }
}
