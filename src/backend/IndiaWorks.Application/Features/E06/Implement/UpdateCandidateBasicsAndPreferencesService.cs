using System.Diagnostics;
using IndiaWorks.Domain.E06;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Patches the authenticated candidate's own basics and preferences: display name, default
/// location, work preferences and relocation intent.
///
/// The slice is deliberately progressive: a candidate can supply any single field without having
/// a complete profile, and no operation here requires occupations, education, skills, credentials,
/// assets or consent to exist first. Completion is advisory (see
/// <see cref="CandidateProfileCompletionPolicy"/>) and is never used as a gate.
///
/// Ordering is fixed and fail-closed: validate the request shape, load only the caller's own
/// profile, prove ownership, validate external references, then mutate through domain behaviour
/// and commit once. A rejected request never mutates state and never returns profile data.
///
/// Candidate privacy is untouched by this slice: discoverability and consent are read back as
/// data only, and no commercial, subscription or entitlement state is consulted or can override
/// them. Logs carry a masked caller reference, the profile id, the applied field names, the
/// outcome and the elapsed time - never a display name, contact value, credential value or token.
/// </summary>
public sealed class UpdateCandidateBasicsAndPreferencesService(
    ICandidateBasicsWriteRepository repository,
    ILogger<UpdateCandidateBasicsAndPreferencesService> logger)
{
    /// <summary>Upper bound for an accepted correlation id, so log input stays bounded.</summary>
    public const int MaxCorrelationIdLength = 100;

    public async Task<UpdateCandidateBasicsAndPreferencesResult> UpdateAsync(
        UpdateCandidateBasicsAndPreferencesRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var startedAt = Stopwatch.GetTimestamp();

        // 1. Validate the request shape before touching persistence.
        if (request.CallerUserAccountId == Guid.Empty)
        {
            return Reject("CallerUserAccountId must not be empty.", null);
        }

        if (request.CandidateProfileId.HasValue && request.CandidateProfileId.Value == Guid.Empty)
        {
            return Reject("CandidateProfileId must not be empty when supplied.", request.CorrelationId);
        }

        if (!IsAcceptableCorrelationId(request.CorrelationId))
        {
            return Reject(
                $"CorrelationId must be at most {MaxCorrelationIdLength} characters and contain no control characters.",
                null);
        }

        if (!HasAnyPatch(request))
        {
            return Reject("At least one field must be supplied to patch.", request.CorrelationId);
        }

        // 2. Load only the records this use case needs: the caller's own profile aggregate.
        var aggregate = request.CandidateProfileId.HasValue
            ? await repository.GetByIdAsync(request.CandidateProfileId.Value, cancellationToken)
            : await repository.GetByUserAccountIdAsync(request.CallerUserAccountId, cancellationToken);

        if (aggregate is null)
        {
            logger.LogWarning(
                "UpdateCandidateBasicsAndPreferences: no candidate profile found for caller {CallerRef} correlation {CorrelationId}",
                MaskGuid(request.CallerUserAccountId),
                request.CorrelationId ?? "-");

            return UpdateCandidateBasicsAndPreferencesResult.Fail(
                UpdateCandidateBasicsAndPreferencesErrorCodes.CandidateProfileNotFound,
                "No candidate profile exists for the authenticated account.");
        }

        // 3. Authorize ownership before any business mutation.
        if (aggregate.Profile.UserAccountId != request.CallerUserAccountId)
        {
            logger.LogWarning(
                "UpdateCandidateBasicsAndPreferences: caller {CallerRef} denied patch of profile {ProfileId} correlation {CorrelationId}",
                MaskGuid(request.CallerUserAccountId),
                aggregate.Profile.Id,
                request.CorrelationId ?? "-");

            return UpdateCandidateBasicsAndPreferencesResult.Fail(
                UpdateCandidateBasicsAndPreferencesErrorCodes.Forbidden,
                "The candidate profile is not owned by the authenticated account.");
        }

        // 4. Validate external references before mutating anything, so a bad reference cannot
        //    leave a half-applied patch.
        if (request.DefaultLocation.IsSpecified && request.DefaultLocation.Value is not null)
        {
            var geographyId = request.DefaultLocation.Value.GeographyId;
            if (geographyId == Guid.Empty)
            {
                return Reject("DefaultLocation.GeographyId must not be empty.", request.CorrelationId);
            }

            if (!await repository.GeographyExistsAsync(geographyId, cancellationToken))
            {
                logger.LogWarning(
                    "UpdateCandidateBasicsAndPreferences: profile {ProfileId} default location references unknown geography correlation {CorrelationId}",
                    aggregate.Profile.Id,
                    request.CorrelationId ?? "-");

                return UpdateCandidateBasicsAndPreferencesResult.Fail(
                    UpdateCandidateBasicsAndPreferencesErrorCodes.GeographyNotFound,
                    "The default location references a geography that does not exist.");
            }
        }

        // 5. Apply the patch. Domain invariants are enforced by the domain models; their
        //    ArgumentException/ArgumentOutOfRangeException is translated to VALIDATION_FAILED so a
        //    rejected value is a stable product result rather than an unhandled failure.
        var appliedFields = new List<string>(4);

        try
        {
            if (request.DisplayName.IsSpecified)
            {
                aggregate.Profile.UpdateDisplayName(request.DisplayName.Value);
                appliedFields.Add("DisplayName");
            }

            if (request.WorkPreferences.IsSpecified)
            {
                var patch = request.WorkPreferences.Value;
                if (patch is null)
                {
                    if (aggregate.WorkPreference is not null)
                    {
                        await repository.RemoveWorkPreferenceAsync(aggregate.WorkPreference, cancellationToken);
                        aggregate = aggregate with { WorkPreference = null };
                    }
                }
                else if (aggregate.WorkPreference is null)
                {
                    aggregate = await AddWorkPreferenceAsync(
                        aggregate,
                        CandidateWorkPreference.Create(
                            aggregate.Profile.Id,
                            patch.PreferredEngagementModes,
                            patch.PreferredWorkModes,
                            patch.PreferredShiftTypeCodes,
                            patch.ExpectedMonthlyMin,
                            patch.ExpectedMonthlyMax,
                            patch.NoticePeriodDays,
                            patch.AvailableFrom,
                            patch.WillingToRelocate),
                        cancellationToken);
                }
                else
                {
                    aggregate.WorkPreference.Update(
                        patch.PreferredEngagementModes,
                        patch.PreferredWorkModes,
                        patch.PreferredShiftTypeCodes,
                        patch.ExpectedMonthlyMin,
                        patch.ExpectedMonthlyMax,
                        patch.NoticePeriodDays,
                        patch.AvailableFrom,
                        patch.WillingToRelocate);
                }

                appliedFields.Add("WorkPreferences");
            }

            if (request.WillingToRelocate.IsSpecified)
            {
                // An explicit relocation patch wins over the relocation carried by the work
                // preference patch, and creates the preference record when none exists yet, so
                // relocation stays patchable on its own.
                if (aggregate.WorkPreference is null)
                {
                    aggregate = await AddWorkPreferenceAsync(
                        aggregate,
                        CandidateWorkPreference.Create(
                            aggregate.Profile.Id,
                            willingToRelocate: request.WillingToRelocate.Value),
                        cancellationToken);
                }
                else
                {
                    aggregate.WorkPreference.SetWillingToRelocate(request.WillingToRelocate.Value);
                }

                appliedFields.Add("WillingToRelocate");
            }

            if (request.DefaultLocation.IsSpecified)
            {
                aggregate = await ApplyDefaultLocationAsync(aggregate, request.DefaultLocation.Value, cancellationToken);
                appliedFields.Add("DefaultLocation");
            }
        }
        catch (Exception exception) when (exception is ArgumentException or ArgumentOutOfRangeException)
        {
            logger.LogWarning(
                "UpdateCandidateBasicsAndPreferences rejected for profile {ProfileId}: {Reason} correlation {CorrelationId}",
                aggregate.Profile.Id,
                exception.Message,
                request.CorrelationId ?? "-");

            return UpdateCandidateBasicsAndPreferencesResult.Fail(
                UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed,
                exception.Message);
        }

        // 6. Commit every staged change in one transaction.
        await repository.SaveChangesAsync(cancellationToken);

        var view = ToView(aggregate);

        logger.LogInformation(
            "UpdateCandidateBasicsAndPreferences succeeded for profile {ProfileId} fields {Fields} elapsed {ElapsedMs}ms correlation {CorrelationId}",
            aggregate.Profile.Id,
            string.Join(',', appliedFields),
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
            request.CorrelationId ?? "-");

        return UpdateCandidateBasicsAndPreferencesResult.Ok(view);
    }

    /// <summary>
    /// Stages a new work-preference record and reflects it in the in-memory aggregate, so the
    /// returned view describes the same state that will be committed by the single save.
    /// </summary>
    private async Task<CandidateBasicsAggregate> AddWorkPreferenceAsync(
        CandidateBasicsAggregate aggregate,
        CandidateWorkPreference workPreference,
        CancellationToken cancellationToken)
    {
        await repository.AddWorkPreferenceAsync(workPreference, cancellationToken);

        return aggregate with { WorkPreference = workPreference };
    }

    /// <summary>
    /// Promotes the supplied geography to the candidate's default (current) location.
    ///
    /// The default location is the existing location-preference row flagged as current, so this
    /// reuses that canonical fact instead of adding a parallel one. An existing preference for the
    /// same geography is updated in place (which also keeps the
    /// UX_CandidateLocationPreferences_Profile_Geography unique index satisfied); otherwise a new
    /// preference is added. Every other preference is demoted in the same unit of work so the
    /// single-current-location invariant holds even before the database index is consulted.
    /// </summary>
    private async Task<CandidateBasicsAggregate> ApplyDefaultLocationAsync(
        CandidateBasicsAggregate aggregate,
        CandidateDefaultLocationPatch? patch,
        CancellationToken cancellationToken)
    {
        if (patch is null)
        {
            // Explicit clear: demote whichever preference is currently the default location.
            foreach (var existing in aggregate.LocationPreferences.Where(p => p.IsCurrentLocation))
            {
                existing.ClearCurrentLocation();
            }

            return aggregate;
        }

        var target = aggregate.LocationPreferences.FirstOrDefault(p => p.GeographyId == patch.GeographyId);

        if (target is null)
        {
            var priority = aggregate.LocationPreferences.Count == 0
                ? 1
                : aggregate.LocationPreferences.Max(p => p.Priority) + 1;

            target = CandidateLocationPreference.Create(
                aggregate.Profile.Id,
                patch.GeographyId,
                patch.RadiusKm,
                priority,
                isCurrentLocation: false,
                patch.WillingToRelocateHere);

            await repository.AddLocationPreferenceAsync(target, cancellationToken);

            aggregate = aggregate with { LocationPreferences = [.. aggregate.LocationPreferences, target] };
        }
        else
        {
            target.Update(
                patch.RadiusKm ?? target.RadiusKm,
                target.Priority,
                patch.WillingToRelocateHere ?? target.WillingToRelocateHere);
        }

        // MarkAsCurrentLocation demotes every other preference in the same unit of work, so the
        // single-default-location invariant holds before the database index is consulted.
        target.MarkAsCurrentLocation(aggregate.LocationPreferences);

        return aggregate;
    }

    private static bool HasAnyPatch(UpdateCandidateBasicsAndPreferencesRequest request) =>
        request.DisplayName.IsSpecified ||
        request.WorkPreferences.IsSpecified ||
        request.WillingToRelocate.IsSpecified ||
        request.DefaultLocation.IsSpecified;

    private static CandidateBasicsView ToView(CandidateBasicsAggregate aggregate) =>
        new(
            ProfileId: aggregate.Profile.Id,
            DisplayName: aggregate.Profile.DisplayName,
            ProfileStatus: aggregate.Profile.ProfileStatus,
            VisibilityStatus: aggregate.Profile.VisibilityStatus,
            DiscoverabilityStatus: aggregate.Profile.DiscoverabilityStatus,
            WorkPreference: aggregate.WorkPreference is null
                ? null
                : new CandidateWorkPreferenceView(
                    aggregate.WorkPreference.PreferredEngagementModes,
                    aggregate.WorkPreference.PreferredWorkModes,
                    aggregate.WorkPreference.PreferredShiftTypeCodes,
                    aggregate.WorkPreference.ExpectedMonthlyMin,
                    aggregate.WorkPreference.ExpectedMonthlyMax,
                    aggregate.WorkPreference.NoticePeriodDays,
                    aggregate.WorkPreference.AvailableFrom,
                    aggregate.WorkPreference.WillingToRelocate),
            LocationPreferences: aggregate.LocationPreferences
                .OrderBy(preference => preference.Priority)
                .ThenBy(preference => preference.GeographyId)
                .Select(preference => new CandidateLocationPreferenceView(
                    preference.Id,
                    preference.GeographyId,
                    preference.RadiusKm,
                    preference.Priority,
                    preference.IsCurrentLocation,
                    preference.WillingToRelocateHere))
                .ToList());

    private UpdateCandidateBasicsAndPreferencesResult Reject(string message, string? correlationId)
    {
        logger.LogWarning(
            "UpdateCandidateBasicsAndPreferences rejected: {Reason} correlation {CorrelationId}",
            message,
            correlationId ?? "-");

        return UpdateCandidateBasicsAndPreferencesResult.Fail(
            UpdateCandidateBasicsAndPreferencesErrorCodes.ValidationFailed,
            message);
    }

    private static bool IsAcceptableCorrelationId(string? correlationId)
    {
        if (string.IsNullOrEmpty(correlationId))
            return true;

        if (correlationId.Length > MaxCorrelationIdLength)
            return false;

        return !correlationId.Any(char.IsControl);
    }

    /// <summary>
    /// Logs a stable, non-reversible short reference for a user account id instead of the raw id.
    /// </summary>
    private static string MaskGuid(Guid value) => value.ToString("N")[..8] + "…";
}
