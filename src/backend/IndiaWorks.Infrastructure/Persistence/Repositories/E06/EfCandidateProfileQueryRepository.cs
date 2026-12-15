using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Domain.E06;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E06;

/// <summary>
/// Read-only EF Core adapter for the candidate's own progressive profile.
///
/// The profile header and each progressive-profile collection are loaded as one
/// <c>AsNoTracking</c> projection per set and assembled into a single snapshot. One bounded
/// query per collection avoids both the cartesian explosion of a single joined query and the
/// N+1 pattern that lazy loading would produce while projecting. No lazy loading is enabled,
/// and no write surface is exposed by this adapter.
/// </summary>
public sealed class EfCandidateProfileQueryRepository(AppDbContext dbContext) : ICandidateProfileQueryRepository
{
    public async Task<CandidateProfileSnapshot?> GetByUserAccountIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default)
    {
        if (userAccountId == Guid.Empty)
            return null;

        var profile = await dbContext.CandidateProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserAccountId == userAccountId, cancellationToken);

        return profile is null ? null : await BuildSnapshotAsync(profile, cancellationToken);
    }

    public async Task<CandidateProfileSnapshot?> GetByIdAsync(
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        if (candidateProfileId == Guid.Empty)
            return null;

        var profile = await dbContext.CandidateProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == candidateProfileId, cancellationToken);

        return profile is null ? null : await BuildSnapshotAsync(profile, cancellationToken);
    }

    private async Task<CandidateProfileSnapshot> BuildSnapshotAsync(
        CandidateProfile profile,
        CancellationToken cancellationToken)
    {
        var profileId = profile.Id;

        var occupations = await dbContext.CandidateOccupations
            .AsNoTracking()
            .Where(x => x.CandidateProfileId == profileId)
            .Select(x => new CandidateOccupationSnapshot(
                x.Id,
                x.RoleId,
                x.SpecialisationId,
                x.IsPrimary,
                x.IsCurrent,
                x.ExperienceMonths,
                x.VerificationStatus))
            .ToListAsync(cancellationToken);

        var workPreference = await dbContext.CandidateWorkPreferences
            .AsNoTracking()
            .Where(x => x.CandidateProfileId == profileId)
            .Select(x => new CandidateWorkPreferenceSnapshot(
                x.PreferredEngagementModes,
                x.PreferredWorkModes,
                x.PreferredShiftTypeCodes,
                x.ExpectedMonthlyMin,
                x.ExpectedMonthlyMax,
                x.NoticePeriodDays,
                x.AvailableFrom,
                x.WillingToRelocate))
            .FirstOrDefaultAsync(cancellationToken);

        var locationPreferences = await dbContext.CandidateLocationPreferences
            .AsNoTracking()
            .Where(x => x.CandidateProfileId == profileId)
            .Select(x => new CandidateLocationPreferenceSnapshot(
                x.Id,
                x.GeographyId,
                x.RadiusKm,
                x.Priority,
                x.IsCurrentLocation,
                x.WillingToRelocateHere))
            .ToListAsync(cancellationToken);

        var educations = await dbContext.CandidateEducations
            .AsNoTracking()
            .Where(x => x.CandidateProfileId == profileId)
            .Select(x => new CandidateEducationSnapshot(
                x.Id,
                x.EducationLevelCode,
                x.CourseCode,
                x.FieldOfStudy,
                x.Institution,
                x.CompletionYear,
                x.IsHighest,
                x.VerificationStatus))
            .ToListAsync(cancellationToken);

        var skills = await dbContext.CandidateSkills
            .AsNoTracking()
            .Where(x => x.CandidateProfileId == profileId)
            .Select(x => new CandidateSkillSnapshot(
                x.Id,
                x.SkillId,
                x.Proficiency,
                x.ExperienceMonths,
                x.LastUsedDate,
                x.VerificationStatus))
            .ToListAsync(cancellationToken);

        var languages = await dbContext.CandidateLanguages
            .AsNoTracking()
            .Where(x => x.CandidateProfileId == profileId)
            .Select(x => new CandidateLanguageSnapshot(
                x.Id,
                x.LanguageCode,
                x.SpeakingLevel,
                x.ReadingLevel,
                x.WritingLevel))
            .ToListAsync(cancellationToken);

        // Only the presence of protected credential material is projected; the hash, encrypted
        // value and masked display are deliberately never read into the snapshot.
        var credentials = await dbContext.CandidateCredentials
            .AsNoTracking()
            .Where(x => x.CandidateProfileId == profileId)
            .Select(x => new CandidateCredentialSnapshot(
                x.Id,
                x.CredentialTypeId,
                x.Issuer,
                x.IssueDate,
                x.ExpiryDate,
                x.CredentialNumberHash != null,
                x.VerificationStatus))
            .ToListAsync(cancellationToken);

        var assets = await dbContext.CandidateAssets
            .AsNoTracking()
            .Where(x => x.CandidateProfileId == profileId)
            .Select(x => new CandidateAssetSnapshot(
                x.Id,
                x.AssetTypeId,
                x.OwnershipStatus,
                x.VerificationStatus))
            .ToListAsync(cancellationToken);

        var consents = await dbContext.CandidateConsents
            .AsNoTracking()
            .Where(x => x.CandidateProfileId == profileId)
            .Select(x => new CandidateConsentSnapshot(
                x.Purpose,
                x.NoticeVersion,
                x.Status,
                x.GrantedAt,
                x.WithdrawnAt,
                x.ExpiresAt))
            .ToListAsync(cancellationToken);

        return new CandidateProfileSnapshot(
            ProfileId: profile.Id,
            UserAccountId: profile.UserAccountId,
            DisplayName: profile.DisplayName,
            ProfileStatus: profile.ProfileStatus,
            VisibilityStatus: profile.VisibilityStatus,
            DiscoverabilityStatus: profile.DiscoverabilityStatus,
            CreatedAt: profile.CreatedAt,
            Occupations: occupations,
            WorkPreference: workPreference,
            LocationPreferences: locationPreferences,
            Educations: educations,
            Skills: skills,
            Languages: languages,
            Credentials: credentials,
            Assets: assets,
            Consents: consents);
    }
}
