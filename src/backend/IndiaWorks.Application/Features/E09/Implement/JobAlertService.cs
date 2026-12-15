using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E09.Implement;

public sealed class JobAlertService(
    IJobAlertRepository repository,
    ILogger<JobAlertService> logger)
{
    public async Task<SaveJobSearchResult> SaveJobSearchAsync(
        SaveJobSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.CandidateProfileId == Guid.Empty)
            return SaveJobSearchResult.Fail(AlertErrorCodes.ValidationFailed, "CandidateProfileId cannot be empty.");
        if (string.IsNullOrWhiteSpace(request.FilterJson))
            return SaveJobSearchResult.Fail(AlertErrorCodes.ValidationFailed, "FilterJson cannot be empty.");

        try
        {
            SavedJobSearch? existing = null;
            if (request.Id.HasValue && request.Id.Value != Guid.Empty)
            {
                existing = await repository.GetSavedSearchByIdAsync(request.Id.Value, cancellationToken);
                if (existing != null && existing.CandidateProfileId != request.CandidateProfileId)
                    return SaveJobSearchResult.Fail(AlertErrorCodes.Forbidden, "Cannot modify saved search owned by another candidate.");
            }
            else if (!string.IsNullOrWhiteSpace(request.Name))
            {
                existing = await repository.GetSavedSearchByNameAsync(request.CandidateProfileId, request.Name, cancellationToken);
            }

            if (existing != null)
            {
                existing.Update(request.FilterJson, request.Name, request.SortCode, request.IsDefault);
                await repository.UpdateSavedSearchAsync(existing, cancellationToken);
                if (request.IsDefault)
                    await repository.ClearDefaultSavedSearchesAsync(request.CandidateProfileId, existing.Id, cancellationToken);

                logger.LogInformation("Updated saved search {SearchId} for candidate {CandidateId}",
                    existing.Id, request.CandidateProfileId);
                return SaveJobSearchResult.Ok(existing);
            }

            var created = SavedJobSearch.Create(
                request.CandidateProfileId,
                request.FilterJson,
                request.Name,
                request.SortCode,
                request.IsDefault);

            await repository.AddSavedSearchAsync(created, cancellationToken);
            if (request.IsDefault)
                await repository.ClearDefaultSavedSearchesAsync(request.CandidateProfileId, created.Id, cancellationToken);

            logger.LogInformation("Created saved search {SearchId} for candidate {CandidateId}",
                created.Id, request.CandidateProfileId);
            return SaveJobSearchResult.Ok(created);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error saving search for candidate {CandidateId}", request.CandidateProfileId);
            return SaveJobSearchResult.Fail(AlertErrorCodes.InternalError, "Failed to save search.");
        }
    }

    public async Task<bool> DeleteSavedJobSearchAsync(
        Guid id,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty || candidateProfileId == Guid.Empty)
            return false;

        var existing = await repository.GetSavedSearchByIdAsync(id, cancellationToken);
        if (existing is null || existing.CandidateProfileId != candidateProfileId)
            return false;

        await repository.DeleteSavedSearchAsync(existing, cancellationToken);
        logger.LogInformation("Deleted saved search {SearchId} for candidate {CandidateId}", id, candidateProfileId);
        return true;
    }

    public async Task<IReadOnlyList<SavedJobSearch>> GetSavedSearchesAsync(
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        if (candidateProfileId == Guid.Empty)
            return Array.Empty<SavedJobSearch>();

        return await repository.GetSavedSearchesByCandidateAsync(candidateProfileId, cancellationToken);
    }

    public async Task<JobAlertResult> CreateJobAlertAsync(
        CreateJobAlertRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.CandidateProfileId == Guid.Empty)
            return JobAlertResult.Fail(AlertErrorCodes.ValidationFailed, "CandidateProfileId cannot be empty.");
        if (!AlertChannel.IsValid(request.Channel))
            return JobAlertResult.Fail(AlertErrorCodes.ValidationFailed, $"Invalid alert channel: {request.Channel}");
        if (!AlertFrequency.IsValid(request.Frequency))
            return JobAlertResult.Fail(AlertErrorCodes.ValidationFailed, $"Invalid alert frequency: {request.Frequency}");

        // Mandatory explicit channel opt-in check
        if (!request.ExplicitChannelOptIn)
        {
            logger.LogWarning("Channel opt-in rejected for candidate {CandidateId} on channel {Channel}",
                request.CandidateProfileId, request.Channel);
            return JobAlertResult.Fail(AlertErrorCodes.ChannelNotOptedIn,
                $"Explicit opt-in is required to subscribe to alerts via {request.Channel}.");
        }

        try
        {
            string filterJson = request.FilterJson ?? string.Empty;
            string? name = request.Name;

            if (request.SavedJobSearchId.HasValue && request.SavedJobSearchId.Value != Guid.Empty)
            {
                var savedSearch = await repository.GetSavedSearchByIdAsync(request.SavedJobSearchId.Value, cancellationToken);
                if (savedSearch is null)
                    return JobAlertResult.Fail(AlertErrorCodes.NotFound, "Specified SavedJobSearch does not exist.");
                if (savedSearch.CandidateProfileId != request.CandidateProfileId)
                    return JobAlertResult.Fail(AlertErrorCodes.Forbidden, "Cannot attach alert to saved search of another candidate.");

                filterJson = savedSearch.FilterJson;
                name ??= savedSearch.Name;
            }

            if (string.IsNullOrWhiteSpace(filterJson))
                return JobAlertResult.Fail(AlertErrorCodes.ValidationFailed, "FilterJson must be provided directly or via SavedJobSearch.");

            var subscription = JobAlertSubscription.Create(
                request.CandidateProfileId,
                filterJson,
                request.SavedJobSearchId,
                name,
                request.Channel,
                request.Frequency,
                request.Timezone ?? "Asia/Kolkata",
                request.QuietHoursStart,
                request.QuietHoursEnd);

            await repository.AddSubscriptionAsync(subscription, cancellationToken);

            logger.LogInformation("Created job alert subscription {SubscriptionId} for candidate {CandidateId} on {Channel}",
                subscription.Id, request.CandidateProfileId, request.Channel);

            return JobAlertResult.Ok(subscription);
        }
        catch (ArgumentException ex)
        {
            return JobAlertResult.Fail(AlertErrorCodes.ValidationFailed, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating job alert for candidate {CandidateId}", request.CandidateProfileId);
            return JobAlertResult.Fail(AlertErrorCodes.InternalError, "Failed to create job alert subscription.");
        }
    }

    public async Task<JobAlertResult> UpdateJobAlertAsync(
        UpdateJobAlertRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Id == Guid.Empty || request.CandidateProfileId == Guid.Empty)
            return JobAlertResult.Fail(AlertErrorCodes.ValidationFailed, "Id and CandidateProfileId are required.");
        if (!AlertChannel.IsValid(request.Channel))
            return JobAlertResult.Fail(AlertErrorCodes.ValidationFailed, $"Invalid alert channel: {request.Channel}");
        if (!AlertFrequency.IsValid(request.Frequency))
            return JobAlertResult.Fail(AlertErrorCodes.ValidationFailed, $"Invalid alert frequency: {request.Frequency}");

        if (!request.ExplicitChannelOptIn)
            return JobAlertResult.Fail(AlertErrorCodes.ChannelNotOptedIn, $"Explicit opt-in is required for channel {request.Channel}.");

        try
        {
            var existing = await repository.GetSubscriptionByIdAsync(request.Id, cancellationToken);
            if (existing is null)
                return JobAlertResult.Fail(AlertErrorCodes.NotFound, "Job alert subscription not found.");
            if (existing.CandidateProfileId != request.CandidateProfileId)
                return JobAlertResult.Fail(AlertErrorCodes.Forbidden, "Access denied to subscription.");

            existing.UpdatePreferences(
                request.Channel,
                request.Frequency,
                request.Timezone,
                request.QuietHoursStart,
                request.QuietHoursEnd,
                request.Name);

            await repository.UpdateSubscriptionAsync(existing, cancellationToken);
            return JobAlertResult.Ok(existing);
        }
        catch (ArgumentException ex)
        {
            return JobAlertResult.Fail(AlertErrorCodes.ValidationFailed, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error updating job alert {Id}", request.Id);
            return JobAlertResult.Fail(AlertErrorCodes.InternalError, "Failed to update job alert.");
        }
    }

    public async Task<JobAlertResult> PauseJobAlertAsync(
        Guid id,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetSubscriptionByIdAsync(id, cancellationToken);
        if (existing is null)
            return JobAlertResult.Fail(AlertErrorCodes.NotFound, "Job alert subscription not found.");
        if (existing.CandidateProfileId != candidateProfileId)
            return JobAlertResult.Fail(AlertErrorCodes.Forbidden, "Access denied.");

        existing.Pause();
        await repository.UpdateSubscriptionAsync(existing, cancellationToken);
        return JobAlertResult.Ok(existing);
    }

    public async Task<JobAlertResult> ResumeJobAlertAsync(
        Guid id,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetSubscriptionByIdAsync(id, cancellationToken);
        if (existing is null)
            return JobAlertResult.Fail(AlertErrorCodes.NotFound, "Job alert subscription not found.");
        if (existing.CandidateProfileId != candidateProfileId)
            return JobAlertResult.Fail(AlertErrorCodes.Forbidden, "Access denied.");

        existing.Resume();
        await repository.UpdateSubscriptionAsync(existing, cancellationToken);
        return JobAlertResult.Ok(existing);
    }

    public async Task<bool> DeleteJobAlertAsync(
        Guid id,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        var existing = await repository.GetSubscriptionByIdAsync(id, cancellationToken);
        if (existing is null || existing.CandidateProfileId != candidateProfileId)
            return false;

        await repository.DeleteSubscriptionAsync(existing, cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<JobAlertSubscription>> GetMyJobAlertsAsync(
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        if (candidateProfileId == Guid.Empty)
            return Array.Empty<JobAlertSubscription>();

        return await repository.GetSubscriptionsByCandidateAsync(candidateProfileId, cancellationToken);
    }

    public async Task<JobAlertDeliveriesResult> GetDeliveriesAsync(
        Guid candidateProfileId,
        Guid? subscriptionId,
        int first,
        string? after,
        CancellationToken cancellationToken = default)
    {
        if (candidateProfileId == Guid.Empty)
            return JobAlertDeliveriesResult.Fail(AlertErrorCodes.ValidationFailed, "CandidateProfileId cannot be empty.");

        try
        {
            var (items, totalCount, nextCursor) = await repository.GetDeliveriesAsync(
                candidateProfileId, subscriptionId, first, after, cancellationToken);

            return JobAlertDeliveriesResult.Ok(items, totalCount, nextCursor);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching deliveries for candidate {CandidateId}", candidateProfileId);
            return JobAlertDeliveriesResult.Fail(AlertErrorCodes.InternalError, "Failed to retrieve alert deliveries.");
        }
    }
}
