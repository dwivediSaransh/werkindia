using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Application.Features.E07.Implement
{
    /// <summary>
    /// Executes job search queries with filtering, sorting, and pagination.
    /// </summary>
    public static class JobSearchQueryEngine
    {
        /// <summary>
        /// Executes a job search query with filtering, sorting, and pagination.
        /// </summary>
        /// <param name="projections">The job search projections to search.</param>
        /// <param name="filter">The filter to apply.</param>
        /// <param name="first">The maximum number of items to return.</param>
        /// <param name="after">The cursor after which to return items (encoded).</param>
        /// <param name="sort">The sort order to apply.</param>
        /// <returns>A result containing the page of items and pagination info, or an error.</returns>
        public static Result<JobSearchPage> Execute(
            IEnumerable<JobSearchProjection> projections,
            JobSearchFilter filter,
            int first,
            string? after,
            JobSearchSort sort)
        {
            if (projections == null)
                throw new ArgumentNullException(nameof(projections));
            if (filter == null)
                throw new ArgumentNullException(nameof(filter));
            if (first <= 0)
                throw new ArgumentOutOfRangeException(nameof(first), "First must be greater than zero.");

            // Validate geo filter parameters
            if (filter.Latitude.HasValue != filter.Longitude.HasValue)
            {
                return Result<JobSearchPage>.Fail(JobSearchErrorCodes.InvalidFilter, "Latitude and Longitude must both be provided");
            }
            if (filter.RadiusKm.HasValue && filter.RadiusKm.Value < 0)
            {
                return Result<JobSearchPage>.Fail(JobSearchErrorCodes.InvalidFilter, "Radius cannot be negative");
            }

            // Apply filter
            var filtered = projections.Where(p => IsMatch(p, filter)).ToList();

            // Apply sort
            var sorted = ApplySort(filtered, filter, sort);

            // Apply pagination
            var paginated = ApplyPagination(sorted, first, after, sort);

            return Result<JobSearchPage>.Success(new JobSearchPage(
                paginated.Items,
                new PageInfo(paginated.HasNextPage, paginated.EndCursor)
            ));
        }

        private static bool IsMatch(JobSearchProjection projection, JobSearchFilter filter)
        {
            // Existing filters (from filter properties that are already in the projection)
            if (filter.RoleIds?.Any() == true && !filter.RoleIds.Contains(projection.RoleId.GetValueOrDefault()))
                return false;
            if (filter.SpecialisationIds?.Any() == true && !filter.SpecialisationIds.Contains(projection.SpecialisationId.GetValueOrDefault()))
                return false;
            if (filter.WorkModes?.Any() == true && !filter.WorkModes.Contains(projection.WorkMode))
                return false;
            if (filter.EngagementModes?.Any() == true && !filter.EngagementModes.Contains(projection.EngagementMode))
                return false;
            if (filter.MinMonthlySalary.HasValue && projection.MaxSalary < filter.MinMonthlySalary.Value)
                return false;
            if (filter.MaxMonthlySalary.HasValue && projection.MinSalary > filter.MaxMonthlySalary.Value)
                return false;
            if (filter.MaxExperienceMonths.HasValue && projection.MaxExperienceMonths > filter.MaxExperienceMonths.Value)
                return false;
            if (filter.FresherFriendly.HasValue && projection.FresherFriendly != filter.FresherFriendly.Value)
                return false;
            if (filter.VerifiedEmployerOnly.HasValue && filter.VerifiedEmployerOnly.Value && !projection.IsOrganisationVerified)
                return false;
            if (filter.DirectEmployerOnly.HasValue && filter.DirectEmployerOnly.Value && !projection.DirectEmployer)
                return false;
            if (filter.GeographyIds?.Any() == true && !filter.GeographyIds.Contains(projection.PrimaryGeographyId.GetValueOrDefault()))
                return false;
            if (filter.Urgencies?.Any() == true && !filter.Urgencies.Contains(projection.Urgency))
                return false;
            if (filter.ShiftTypes?.Any() == true && !filter.ShiftTypes.Contains(projection.ShiftType))
                return false;
            if (filter.HasImmediateCall.HasValue && projection.HasImmediateCall != filter.HasImmediateCall.Value)
                return false;
            if (filter.HasWhatsAppContact.HasValue && projection.HasWhatsAppContact != filter.HasWhatsAppContact.Value)
                return false;
            if (filter.PostedAfterUtc.HasValue && projection.PostedAt < filter.PostedAfterUtc.Value)
                return false;
            if (filter.SkillIds?.Any() == true)
            {
                var match = projection.Skills.Any(sb => filter.SkillIds.Contains(sb.SkillId));
                if (!match)
                    return false;
            }
            if (filter.LanguageCodes?.Any() == true)
            {
                var match = projection.Languages.Any(lb => filter.LanguageCodes.Contains(lb.LanguageCode, StringComparer.OrdinalIgnoreCase));
                if (!match)
                    return false;
            }
            if (filter.CredentialTypeIds?.Any() == true)
            {
                var match = projection.Credentials.Any(cb => filter.CredentialTypeIds.Contains(cb.CredentialTypeId));
                if (!match)
                    return false;
            }
            if (filter.AssetTypeIds?.Any() == true)
            {
                var match = projection.Assets.Any(ab => filter.AssetTypeIds.Contains(ab.AssetTypeId));
                if (!match)
                    return false;
            }
            if (filter.BenefitCodes?.Any() == true)
            {
                var match = projection.Benefits.Any(bb => filter.BenefitCodes.Contains(bb.BenefitCode, StringComparer.OrdinalIgnoreCase));
                if (!match)
                    return false;
            }
            if (filter.OrganisationIndustryCodes?.Any() == true && !filter.OrganisationIndustryCodes.Contains(projection.OrganisationIndustryCode))
                return false;
            if (filter.EmployerSectors?.Any() == true && !filter.EmployerSectors.Contains(projection.EmployerSector))
                return false;
            if (filter.EmployeeBands?.Any() == true && !filter.EmployeeBands.Contains(projection.EmployeeBand))
                return false;
            if (filter.SourceTypes?.Any() == true && !filter.SourceTypes.Contains(projection.SourceType))
                return false;
            if (filter.Latitude.HasValue || filter.Longitude.HasValue || filter.RadiusKm.HasValue)
            {
                // Simple distance filtering (to be replaced by proper geo filtering)
                if (!projection.Latitude.HasValue || !projection.Longitude.HasValue)
                    return false;

                // If we are going to do distance filtering, we need both latitude and longitude in the filter.
                if (!filter.Latitude.HasValue || !filter.Longitude.HasValue)
                {
                    // We have a radius but no center? This is an invalid filter for distance.
                    // We'll treat it as no match.
                    return false;
                }

                var projLat = projection.Latitude.Value;
                var projLon = projection.Longitude.Value;
                var filterLat = filter.Latitude.Value;
                var filterLon = filter.Longitude.Value;

                var latDiff = (double)(projLat - filterLat);
                var lonDiff = (double)(projLon - filterLon);
                var distanceKm = Math.Sqrt(latDiff * latDiff + lonDiff * lonDiff) * 111; // rough approximation
                var radiusKm = filter.RadiusKm.GetValueOrDefault(decimal.MaxValue);
                if (distanceKm > (double)radiusKm)
                    return false;
            }

            return true;
        }

        private static IReadOnlyList<JobSearchProjection> ApplySort(IReadOnlyList<JobSearchProjection> projections, JobSearchFilter filter, JobSearchSort sort)
        {
            return sort switch
            {
                JobSearchSort.Relevance => 
                    filter.Latitude.HasValue && filter.Longitude.HasValue && filter.RadiusKm.HasValue
                        ? projections
                            .OrderBy(p => 
                                (p.Latitude.HasValue && p.Longitude.HasValue) 
                                    ? CalculateDistanceKm(p.Latitude.Value, p.Longitude.Value, 
                                                      filter.Latitude.GetValueOrDefault(), filter.Longitude.GetValueOrDefault()) 
                                    : double.MaxValue)
                            .ThenBy(p => p.Id)
                            .ToList()
                        : projections
                            .OrderByDescending(p => p.Urgency)
                            .ThenByDescending(p => p.PostedAt)
                            .ThenBy(p => p.Id)
                            .ToList(),
                JobSearchSort.Newest => projections
                    .OrderByDescending(p => p.PostedAt)
                    .ThenBy(p => p.Id)
                    .ToList(),
                JobSearchSort.Nearest => 
                    filter.Latitude.HasValue && filter.Longitude.HasValue
                        ? projections
                            .OrderBy(p => 
                                (p.Latitude.HasValue && p.Longitude.HasValue) 
                                    ? CalculateDistanceKm(p.Latitude.Value, p.Longitude.Value, 
                                                          filter.Latitude.GetValueOrDefault(), filter.Longitude.GetValueOrDefault()) 
                                    : double.MaxValue)
                            .ThenBy(p => p.Id)
                            .ToList()
                        : projections
                            .OrderByDescending(p => p.Urgency)
                            .ThenByDescending(p => p.PostedAt)
                            .ThenBy(p => p.Id)
                            .ToList(),
                JobSearchSort.Salary => projections
                    .OrderByDescending(p => p.MaxSalary ?? 0m)
                    .ThenBy(p => p.Id)
                    .ToList(),
                _ => projections.OrderBy(p => p.Id).ToList()
            };
        }

        private static string GetSortValue(JobSearchProjection projection, JobSearchSort sort)
        {
            return sort switch
            {
                JobSearchSort.Salary => (projection.MaxSalary ?? projection.MinSalary ?? 0m).ToString("F2"),
                JobSearchSort.Relevance => $"{(int)projection.Urgency}_{projection.PostedAt?.Ticks ?? 0}",
                _ => (projection.PostedAt ?? projection.CreatedAt).Ticks.ToString()
            };
        }

        private static double CalculateDistanceKm(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
        {
            var latDiff = (double)(lat1 - lat2);
            var lonDiff = (double)(lon1 - lon2);
            return Math.Sqrt(latDiff * latDiff + lonDiff * lonDiff) * 111; // rough approximation in km
        }

        private static (IReadOnlyList<JobSearchProjection> Items, bool HasNextPage, string? EndCursor) ApplyPagination(
            IReadOnlyList<JobSearchProjection> sorted,
            int first,
            string? after,
            JobSearchSort sort)
        {
            int startIndex = 0;
            if (!string.IsNullOrEmpty(after))
            {
                if (JobSearchCursor.TryDecode(after, out var cursor, out _))
                {
                    // Find the index of the cursor in the sorted list
                    for (int i = 0; i < sorted.Count; i++)
                    {
                        var projection = sorted[i];
                        if (projection != null && cursor != null && projection.Id == cursor.Id)
                        {
                            startIndex = i + 1;
                            break;
                        }
                    }
                }
            }

            var page = sorted.Skip(startIndex).Take(first).ToList();
            var hasNextPage = sorted.Count > startIndex + first;
            string? endCursor = null;
            if (page.Count > 0)
            {
                var lastItem = page[^1];
                var sortValue = GetSortValue(lastItem, sort);
                // Convert domain sort to implement sort for cursor
                JobSort jobSort = sort switch
                {
                    JobSearchSort.Relevance => JobSort.Relevance,
                    JobSearchSort.Newest => JobSort.Newest,
                    JobSearchSort.Nearest => JobSort.Nearest,
                    JobSearchSort.Salary => JobSort.SalaryHighToLow,
                    _ => JobSort.Relevance
                };
                endCursor = new JobSearchCursor(jobSort, sortValue, lastItem.Id).Encode();
            }

            return (page, hasNextPage, endCursor);
        }
    }

    /// <summary>
    /// Represents a page of job search results.
    /// </summary>
    public record JobSearchPage(
        IReadOnlyList<JobSearchProjection> Items,
        PageInfo PageInfo
    );

    /// <summary>
    /// Pagination information.
    /// </summary>
    public record PageInfo(
        bool HasNextPage,
        string? EndCursor
    );

    /// <summary>
    /// Represents a result of an operation that can either succeed with a value or fail with an error.
    /// </summary>
    /// <typeparam name="T">The type of the value on success.</typeparam>
    public sealed class Result<T>
    {
        public bool IsSuccess { get; }
        public T? Value { get; }
        public string? ErrorCode { get; }
        public string? ErrorMessage { get; }

        private Result(T? value, string? errorCode, string? errorMessage)
        {
            Value = value;
            IsSuccess = errorCode == null;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
        }

        public static Result<T> Success(T value) => new(value, null, null);
        public static Result<T> Fail(string errorCode, string errorMessage) => new(default, errorCode, errorMessage);
    }
}