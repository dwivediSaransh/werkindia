using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Application.Features.E07.Implement
{
    /// <summary>
    /// Service for searching job search projections using filters.
    /// </summary>
    /// <remarks>
    /// ponytail: IW8-143 temporary in-memory filtering; ceiling: IW8-148 (expose GraphQL search) will use this service; upgrade path: replace with database filtering in IW8-XXX (infrastructure update)
    /// </remarks>
    public sealed class JobSearchService
    {
        private readonly IJobSearchProjectionRepository _projectionRepository;

        public JobSearchService(IJobSearchProjectionRepository projectionRepository)
        {
            _projectionRepository = projectionRepository ?? throw new ArgumentNullException(nameof(projectionRepository));
        }

        /// <summary>
        /// Searches for job projections matching the given criteria.
        /// </summary>
        /// <param name="criteria">The search criteria.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>A list of matching job search projections.</returns>
        public async Task<IReadOnlyList<JobSearchProjection>> SearchAsync(JobSearchCriteria criteria, CancellationToken cancellationToken = default)
        {
            if (criteria == null)
            {
                throw new ArgumentNullException(nameof(criteria));
            }

            // Get all projections from the repository (temporary ponytail: in-memory processing)
            var allProjections = await _projectionRepository.GetAllAsync(cancellationToken);

            // Apply filters in memory
            var filtered = allProjections.Where(p => MatchesCriteria(p, criteria)).ToList();

            return filtered;
        }

        /// <summary>
        /// Converts a Guid to its projected form (first 8 bytes preserved, last 8 bytes zeroed).
        /// This matches how IDs are stored in the projection bridges.
        /// </summary>
        private static Guid ConvertToProjectedGuid(Guid guid)
        {
            long idAsLong = BitConverter.ToInt64(guid.ToByteArray(), 0);
            return CreateGuidFromId(idAsLong);
        }

        private bool MatchesCriteria(JobSearchProjection projection, JobSearchCriteria criteria)
        {
            // Existing filters (from criteria properties that are already in the projection)
            if (criteria.JobFamilyIds?.Any() == true && !criteria.JobFamilyIds.Contains(projection.JobFamilyId.GetValueOrDefault()))
                return false;
            if (criteria.RoleIds?.Any() == true && !criteria.RoleIds.Contains(projection.RoleId.GetValueOrDefault()))
                return false;
            if (criteria.SpecialisationIds?.Any() == true && !criteria.SpecialisationIds.Contains(projection.SpecialisationId.GetValueOrDefault()))
                return false;
            if (criteria.OrganisationIndustryCodes?.Any() == true && !criteria.OrganisationIndustryCodes.Contains(projection.OrganisationIndustryCode))
                return false;
            if (criteria.EmployerSectors?.Any() == true && !criteria.EmployerSectors.Contains(projection.EmployerSector))
                return false;
            if (criteria.EducationLevelCodes?.Any() == true && !criteria.EducationLevelCodes.Contains(projection.MinEducationLevelCode))
                return false;
            if (criteria.MinExperienceMonths.HasValue && projection.MinExperienceMonths < criteria.MinExperienceMonths.Value)
                return false;
            if (criteria.MaxExperienceMonths.HasValue && projection.MaxExperienceMonths > criteria.MaxExperienceMonths.Value)
                return false;
            if (criteria.EngagementModes?.Any() == true && !criteria.EngagementModes.Contains(projection.EngagementMode))
                return false;
            if (criteria.WorkModes?.Any() == true && !criteria.WorkModes.Contains(projection.WorkMode))
                return false;
            if (criteria.HiringUrgencies?.Any() == true && !criteria.HiringUrgencies.Contains(projection.Urgency))
                return false;
            if (criteria.GeographyIds?.Any() == true && !criteria.GeographyIds.Contains(projection.PrimaryGeographyId.GetValueOrDefault()))
                return false;
            if (criteria.Latitude.HasValue || criteria.Longitude.HasValue || criteria.RadiusKm.HasValue)
            {
                // Simple distance filtering (ponytail: temporary, to be replaced by proper geo filtering)
                if (!projection.Latitude.HasValue || !projection.Longitude.HasValue)
                    return false;

                // If we are going to do distance filtering, we need both latitude and longitude in the criteria.
                if (!criteria.Latitude.HasValue || !criteria.Longitude.HasValue)
                {
                    // We have a radius but no center? This is an invalid filter for distance.
                    // We'll treat it as no match.
                    return false;
                }

                var projLat = projection.Latitude.Value;
                var projLon = projection.Longitude.Value;
                var critLat = criteria.Latitude.Value;
                var critLon = criteria.Longitude.Value;

                var latDiff = (double)(projLat - critLat);
                var lonDiff = (double)(projLon - critLon);
                var distanceKm = Math.Sqrt(latDiff * latDiff + lonDiff * lonDiff) * 111; // rough approximation
                var radiusKm = criteria.RadiusKm.GetValueOrDefault(decimal.MaxValue);
                if (distanceKm > (double)radiusKm)
                    return false;
            }
            if (criteria.MonthlyMinSalary.HasValue && projection.MaxSalary < criteria.MonthlyMinSalary.Value)
                return false;
            if (criteria.MonthlyMaxSalary.HasValue && projection.MinSalary > criteria.MonthlyMaxSalary.Value)
                return false;
            if (criteria.PostedAfterUtc.HasValue && projection.PostedAt < criteria.PostedAfterUtc.Value)
                return false;
            if (criteria.EmployeeBands?.Any() == true && !criteria.EmployeeBands.Contains(projection.EmployeeBand))
                return false;
            if (criteria.VerifiedEmployerOnly && !projection.IsOrganisationVerified)
                return false;
            if (criteria.DirectEmployerOnly && !projection.DirectEmployer)
                return false;
            if (criteria.FresherFriendly.HasValue && projection.FresherFriendly != criteria.FresherFriendly.Value)
                return false;
            if (criteria.HasImmediateCall.HasValue && projection.HasImmediateCall != criteria.HasImmediateCall.Value)
                return false;
            if (criteria.HasWhatsAppContact.HasValue && projection.HasWhatsAppContact != criteria.HasWhatsAppContact.Value)
                return false;

            // New filters: skills, languages, credentials, assets, benefits
            if (criteria.SkillIds?.Any() == true)
            {
                var projectedSkillIds = criteria.SkillIds.Select(ConvertToProjectedGuid);
                var match = projection.Skills.Any(sb => projectedSkillIds.Contains(sb.SkillId));
                if (!match)
                    return false;
            }
            if (criteria.CredentialTypeIds?.Any() == true)
            {
                var projectedCredentialIds = criteria.CredentialTypeIds.Select(ConvertToProjectedGuid);
                var match = projection.Credentials.Any(cb => projectedCredentialIds.Contains(cb.CredentialTypeId));
                if (!match)
                    return false;
            }

            if (criteria.LanguageCodes?.Any() == true)
            {
                var match = projection.Languages.Any(lb => criteria.LanguageCodes.Contains(lb.LanguageCode, StringComparer.OrdinalIgnoreCase));
                if (!match)
                    return false;
            }
            if (criteria.AssetTypeIds?.Any() == true)
            {
                var projectedAssetIds = criteria.AssetTypeIds.Select(ConvertToProjectedGuid);
                var match = projection.Assets.Any(ab => projectedAssetIds.Contains(ab.AssetTypeId));
                if (!match)
                    return false;
            }
            if (criteria.BenefitTypeIds?.Any() == true)
            {
                var match = projection.Benefits.Any(bb => criteria.BenefitTypeIds.Contains(bb.BenefitTypeId));
                if (!match)
                    return false;
            }
            if (criteria.BenefitCodes?.Any() == true)
            {
                var match = projection.Benefits.Any(bb => criteria.BenefitCodes.Contains(bb.BenefitCode, StringComparer.OrdinalIgnoreCase));
                if (!match)
                    return false;
            }
            if (criteria.ShiftTypes?.Any() == true)
            {
                // Note: ShiftTypes is not in the projection; we assume it's handled elsewhere or not yet implemented
                // This is a ponytail: temporary handling; to be implemented when shift data is available
                // For now, we ignore this filter
            }

            return true;
        }

        /// <summary>
        /// Creates a Guid from a long value (used for ID conversion).
        /// </summary>
        private static Guid CreateGuidFromId(long id)
        {
            byte[] bytes = new byte[16];
            Buffer.BlockCopy(BitConverter.GetBytes(id), 0, bytes, 0, 8);
            // bytes 8-15 remain 0
            return new Guid(bytes);
        }
    }
}
