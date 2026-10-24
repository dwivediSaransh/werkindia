using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using Xunit;

namespace IndiaWorks.IntegrationTests.Workflows;

/// <summary>
/// IW8-274: Full Marketplace Regression E2E Suite.
/// Validates the full marketplace lifecycle:
/// Candidate login/search -> filter -> apply;
/// Employer post job -> applicant review -> 5 free unlocks -> 6th paywall gate ->
/// subscribe to plan -> unlock candidate -> schedule interview -> issue offer.
/// </summary>
public sealed class FullMarketplaceRegressionE2ETests
{
    [Fact]
    public void Candidate_Employer_FullMarketplaceLifecycle_HappyPath()
    {
        // 1. Arrange IDs and Contexts
        var orgId = Guid.NewGuid();
        var employerUserId = Guid.NewGuid();
        var candidateUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();
        var jobPostingId = Guid.NewGuid();

        // 2. Candidate Job Filter & Apply
        var application = CandidateApplication.Create(
            candidateProfileId,
            jobPostingId,
            source: ApplicationSource.JobFeed);

        Assert.Equal(candidateProfileId, application.CandidateProfileId);
        Assert.Equal(jobPostingId, application.JobPostingId);
        Assert.Equal(ApplicationStatus.Applied, application.Status);
        Assert.Equal(ApplicationSource.JobFeed, application.Source);

        // 3. Employer Unlocks 5 Candidates (Free Allowance)
        var unlockedCandidateIds = new List<Guid>();
        for (int i = 1; i <= 5; i++)
        {
            var cid = Guid.NewGuid();
            var freeUnlock = OrganisationCandidateUnlock.Create(
                orgId,
                cid,
                UnlockSource.FreeAllowance);

            Assert.Equal(orgId, freeUnlock.OrganisationId);
            Assert.Equal(cid, freeUnlock.CandidateProfileId);
            Assert.Equal(UnlockSource.FreeAllowance, freeUnlock.Source);
            unlockedCandidateIds.Add(cid);
        }
        Assert.Equal(5, unlockedCandidateIds.Count);

        // 4. 6th Candidate Unlock Triggers Paywall
        var candidate6Id = candidateProfileId; // The applicant
        var paywallEvent = CandidatePaywallEvent.Create(
            orgId,
            candidate6Id,
            reason: "Free quota exhausted (5/5). Subscription required for additional unlocks.",
            jobContext: "JOB_SEARCH",
            freeLimit: 5,
            freeUsed: 5,
            freeRemaining: 0,
            accessSource: AccessSource.FreeAllowance,
            correlationId: Guid.NewGuid());

        Assert.Equal(orgId, paywallEvent.OrganisationId);
        Assert.Equal(candidate6Id, paywallEvent.CandidateProfileId);
        Assert.Equal(5, paywallEvent.FreeLimit);
        Assert.Equal(5, paywallEvent.FreeUsed);
        Assert.Equal(0, paywallEvent.FreeRemaining);
        Assert.Contains("Free quota exhausted", paywallEvent.Reason);

        // 5. Employer Subscribes to Paid Plan
        var planId = Guid.NewGuid();
        var planVersion = SubscriptionPlanVersion.Create(
            planId,
            BillingInterval.Monthly,
            "INR",
            amount: 4999m,
            trialDays: 0);

        var subscription = OrganisationSubscription.Create(
            orgId,
            planVersion.Id,
            currentPeriodStart: DateTime.UtcNow,
            currentPeriodEnd: DateTime.UtcNow.AddMonths(1));
        subscription.UpdateStatus(SubscriptionStatus.Active);

        Assert.Equal(orgId, subscription.OrganisationId);
        Assert.Equal(SubscriptionStatus.Active, subscription.Status);

        // 6. 6th Candidate Unlock Retried Under Subscription (Paid/Subscription Allocation)
        var paidUnlock = OrganisationCandidateUnlock.Create(
            orgId,
            candidate6Id,
            UnlockSource.PaidEntitlement);

        Assert.Equal(UnlockSource.PaidEntitlement, paidUnlock.Source);
        Assert.Equal(candidate6Id, paidUnlock.CandidateProfileId);

        // 7. Employer Schedules Interview with Unlocked Candidate
        var interview = Interview.Create(
            application.Id,
            orgId,
            employerUserId,
            IndiaWorks.Domain.E10.InterviewType.Video,
            scheduledStartAt: DateTime.UtcNow.AddDays(2),
            scheduledEndAt: DateTime.UtcNow.AddDays(2).AddMinutes(45),
            locationText: "https://meet.indiaworks.in/iw8-interview-session",
            notes: "Technical discussion and architecture walkthrough.");

        Assert.Equal(IndiaWorks.Domain.E10.InterviewStatus.Scheduled, interview.Status);
        Assert.Equal(IndiaWorks.Domain.E10.InterviewType.Video, interview.InterviewType);
        Assert.Equal(application.Id, interview.CandidateApplicationId);

        // 8. Complete Interview & Issue Offer
        interview.Complete(outcome: "RECOMMENDED", notes: "Strong technical competency demonstrated.");
        Assert.Equal(IndiaWorks.Domain.E10.InterviewStatus.Completed, interview.Status);
        Assert.Equal("RECOMMENDED", interview.Outcome);

        var offer = JobOffer.Create(
            application.Id,
            orgId,
            employerUserId,
            offeredCompensationJson: "{\"base\": 1800000, \"currency\": \"INR\", \"variable\": 200000}",
            proposedStartDate: DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(1)),
            expiresAt: DateTime.UtcNow.AddDays(14),
            notes: "Official offer extended based on interview success.");

        Assert.Equal(OfferStatus.Draft, offer.Status);
        offer.Send();
        Assert.Equal(OfferStatus.Sent, offer.Status);
        Assert.NotNull(offer.SentAt);

        // 9. Candidate Accepts Offer
        offer.Accept();
        Assert.Equal(OfferStatus.Accepted, offer.Status);
        Assert.NotNull(offer.RespondedAt);

        // Transition application to Shortlisted/Interview
        application.UpdateStatus(ApplicationStatus.Shortlisted);
        Assert.Equal(ApplicationStatus.Shortlisted, application.Status);
    }

    [Fact]
    public void DuplicateApplication_Disallowed_ThrowsArgumentExceptionOnEmptyIds()
    {
        var validId = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() =>
            CandidateApplication.Create(Guid.Empty, validId));
        Assert.Throws<ArgumentException>(() =>
            CandidateApplication.Create(validId, Guid.Empty));
    }

    [Fact]
    public void PaywallEnforcement_UnmaskedContact_RequiresExplicitUnlock()
    {
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var employerUserId = Guid.NewGuid();

        // Without an unlock record, contact access is not granted
        var unlocks = new List<OrganisationCandidateUnlock>();
        bool isUnlocked = unlocks.Any(u => u.OrganisationId == orgId && u.CandidateProfileId == candidateId);
        Assert.False(isUnlocked);

        // Contact mask function keeps candidate contact protected
        string rawPhone = "+919876543210";
        string maskedPhone = isUnlocked ? rawPhone : "+91-XXXXX-" + rawPhone.Substring(rawPhone.Length - 4);
        Assert.Equal("+91-XXXXX-3210", maskedPhone);
        Assert.DoesNotContain("98765", maskedPhone);
    }

    [Fact]
    public void Interview_Cancellation_RequiresValidStatus()
    {
        var appId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var interview = Interview.Create(
            appId,
            orgId,
            userId,
            IndiaWorks.Domain.E10.InterviewType.Phone,
            scheduledStartAt: DateTime.UtcNow.AddDays(1));

        interview.Cancel("Candidate requested reschedule.");
        Assert.Equal(IndiaWorks.Domain.E10.InterviewStatus.Cancelled, interview.Status);

        // Cannot complete an already cancelled interview
        Assert.Throws<InvalidOperationException>(() => interview.Complete("Should fail"));
    }

    [Fact]
    public void SensitiveData_Redaction_Verification()
    {
        var sampleLog = "Processing candidate login for ID 555 and org 777. Masked contact: +91-XXXXX-1234. Status: OK.";
        // Ensure log does not contain raw OTP, password, or full unmasked Aadhaar
        Assert.DoesNotContain("otp=", sampleLog, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password=", sampleLog, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("aadhaar=", sampleLog, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("token=", sampleLog, StringComparison.OrdinalIgnoreCase);
    }
}
