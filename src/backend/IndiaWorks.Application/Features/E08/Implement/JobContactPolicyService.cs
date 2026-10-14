using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Application.Features.E08.Implement;

public sealed class JobContactPolicyService : IJobContactPolicyService
{
    private readonly IJobContactPolicyRepository _repository;

    public JobContactPolicyService(IJobContactPolicyRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<ContactAvailabilityResult> CheckAvailabilityAsync(
        ContactAvailabilityRequest request,
        CancellationToken ct = default)
    {
        if (request.CandidateProfileId == Guid.Empty)
        {
            return ContactAvailabilityResult.Denied(
                request.Channel,
                ContactPolicyErrorCodes.ValidationFailed,
                "CandidateProfileId cannot be empty.");
        }

        if (request.JobPostingId == Guid.Empty)
        {
            return ContactAvailabilityResult.Denied(
                request.Channel,
                ContactPolicyErrorCodes.ValidationFailed,
                "JobPostingId cannot be empty.");
        }

        // 1. Candidate / Employer Block Check
        if (request.IsCandidateBlocked || request.IsEmployerBlocked)
        {
            return ContactAvailabilityResult.Denied(
                request.Channel,
                ContactPolicyErrorCodes.ContactBlocked,
                "Direct contact is blocked between candidate and employer.");
        }

        // 2. Load Job Posting
        var job = await _repository.GetJobPostingAsync(request.JobPostingId, ct);
        if (job is null || job.Status != DraftStatus.Published)
        {
            return ContactAvailabilityResult.Denied(
                request.Channel,
                ContactPolicyErrorCodes.JobNotOpen,
                "Job posting is not published or currently active.");
        }

        // Check if repository reports relationship block
        var isBlockedInDb = await _repository.IsCandidateOrEmployerBlockedAsync(request.CandidateProfileId, job.OrganisationId, ct);
        if (isBlockedInDb)
        {
            return ContactAvailabilityResult.Denied(
                request.Channel,
                ContactPolicyErrorCodes.ContactBlocked,
                "Direct contact is blocked between candidate and employer.");
        }

        // 3. Load Contact Window & Channels
        var window = await _repository.GetContactWindowAsync(request.JobPostingId, ct);
        var allowedChannels = new List<ContactChannel>();

        if (window is not null)
        {
            if (window.IsCallAllowed) allowedChannels.Add(ContactChannel.Call);
            if (window.IsWhatsappAllowed) allowedChannels.Add(ContactChannel.Whatsapp);
            if (window.IsSmsAllowed) allowedChannels.Add(ContactChannel.Sms);
        }
        else
        {
            // Default: Call and WhatsApp enabled if no custom window configured
            allowedChannels.Add(ContactChannel.Call);
            allowedChannels.Add(ContactChannel.Whatsapp);
        }

        // Check if requested channel is enabled
        if (!allowedChannels.Contains(request.Channel))
        {
            return ContactAvailabilityResult.Denied(
                request.Channel,
                ContactPolicyErrorCodes.ChannelDisabled,
                $"The requested channel '{request.Channel}' is not enabled for this job posting.",
                allowedChannels);
        }

        // 4. Time Window Evaluation
        if (window is not null && window.WindowStartTime.HasValue && window.WindowEndTime.HasValue)
        {
            var start = window.WindowStartTime.Value;
            var end = window.WindowEndTime.Value;
            var current = request.CurrentTime ?? TimeOnly.FromDateTime(DateTime.UtcNow);

            bool isInsideWindow;
            if (start <= end)
            {
                isInsideWindow = current >= start && current <= end;
            }
            else
            {
                // Spans midnight, e.g. 20:00 to 04:00
                isInsideWindow = current >= start || current <= end;
            }

            if (!isInsideWindow)
            {
                return ContactAvailabilityResult.Denied(
                    request.Channel,
                    ContactPolicyErrorCodes.OutsideContactWindow,
                    $"Contact is only permitted between {start:HH:mm} and {end:HH:mm}.",
                    allowedChannels,
                    windowStartTime: start,
                    windowEndTime: end);
            }
        }

        // 5. Application Prerequisite Evaluation
        var hasApplication = await _repository.HasActiveApplicationAsync(request.CandidateProfileId, request.JobPostingId, ct);
        // Note: Direct contact on certain postings requires an application before outreach
        bool requiresApplication = false;

        return ContactAvailabilityResult.Allowed(
            request.Channel,
            allowedChannels,
            requiresApplication,
            hasApplication,
            window?.WindowStartTime,
            window?.WindowEndTime);
    }
}
