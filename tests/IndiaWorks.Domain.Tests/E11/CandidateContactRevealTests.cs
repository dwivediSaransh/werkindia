using System;
using System.Threading.Tasks;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using Xunit;

namespace IndiaWorks.Domain.Tests.E11;

public sealed class CandidateContactRevealTests
{
    private static readonly DateTime FixedNow = new(2026, 10, 15, 10, 30, 0, DateTimeKind.Utc);

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }

    [Fact]
    public void Create_WithValidParameters_SetsAuditPropertiesCorrectly()
    {
        var orgId = Guid.NewGuid();
        var employerUserId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var usageId = Guid.NewGuid();

        var reveal = CandidateContactReveal.Create(
            organisationId: orgId,
            employerUserAccountId: employerUserId,
            candidateProfileId: candidateId,
            idempotencyKey: "  reveal-key-001  ",
            jobPostingId: jobId,
            entitlementUsageEventId: usageId,
            revealScope: "phone_only",
            reason: "  Interview scheduling call  ",
            revealedAt: FixedNow);

        Assert.NotEqual(Guid.Empty, reveal.Id);
        Assert.Equal(orgId, reveal.OrganisationId);
        Assert.Equal(employerUserId, reveal.EmployerUserAccountId);
        Assert.Equal(candidateId, reveal.CandidateProfileId);
        Assert.Equal(jobId, reveal.JobPostingId);
        Assert.Equal(usageId, reveal.EntitlementUsageEventId);
        Assert.Equal(CandidateContactRevealScope.PhoneOnly, reveal.RevealScope);
        Assert.Equal("Interview scheduling call", reveal.Reason);
        Assert.Equal("reveal-key-001", reveal.IdempotencyKey);
        Assert.Equal(FixedNow, reveal.RevealedAt);
    }

    [Fact]
    public void Create_WithInvalidParameters_ThrowsExpectedExceptions()
    {
        var validOrg = Guid.NewGuid();
        var validUser = Guid.NewGuid();
        var validCandidate = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() =>
            CandidateContactReveal.Create(Guid.Empty, validUser, validCandidate, "key-1"));

        Assert.Throws<ArgumentException>(() =>
            CandidateContactReveal.Create(validOrg, Guid.Empty, validCandidate, "key-1"));

        Assert.Throws<ArgumentException>(() =>
            CandidateContactReveal.Create(validOrg, validUser, Guid.Empty, "key-1"));

        Assert.Throws<ArgumentException>(() =>
            CandidateContactReveal.Create(validOrg, validUser, validCandidate, "   "));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateContactReveal.Create(validOrg, validUser, validCandidate, new string('k', 121)));

        Assert.Throws<ArgumentException>(() =>
            CandidateContactReveal.Create(validOrg, validUser, validCandidate, "key-1", revealScope: "RAW_AADHAAR"));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateContactReveal.Create(validOrg, validUser, validCandidate, "key-1", reason: new string('r', 201)));

        Assert.Throws<ArgumentException>(() =>
            CandidateContactReveal.Create(
                validOrg,
                validUser,
                validCandidate,
                "key-1",
                revealedAt: new DateTime(2026, 10, 15, 10, 0, 0, DateTimeKind.Local)));
    }

    [Fact]
    public async Task RevealContactAsync_HappyPath_FreeAllowanceUnlock_SeparatesDisclosureFromUnlockAndAuditsWhoWhenJobReason()
    {
        var repository = new InMemoryCandidateContactRevealRepository();
        var service = new CandidateContactRevealAccessService(repository, new FixedTimeProvider(FixedNow));

        var orgId = Guid.NewGuid();
        var employerUserId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Candidate Rahul");
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);

        var consent = CandidateConsent.Create(profile.Id, CandidateConsentPurpose.EmployerContact, "2026-10");
        consent.Grant(FixedNow.AddDays(-2));

        var unlock = OrganisationCandidateUnlock.Create(orgId, profile.Id, UnlockSource.FreeAllowance);

        var request = new CandidateContactRevealAccessRequest(
            OrganisationId: orgId,
            EmployerUserAccountId: employerUserId,
            CandidateProfileId: profile.Id,
            IdempotencyKey: "reveal-free-1",
            CandidateProfile: profile,
            EmployerContactConsent: consent,
            CandidateUnlock: unlock,
            JobPostingId: jobId,
            RevealScope: CandidateContactRevealScope.PhoneEmail,
            Reason: CandidateContactRevealReason.ShortlistFollowUp,
            IsPaidContactRevealEntitled: false); // Free-allowance unlock permits contact reveal without paid entitlement

        var result = await service.RevealContactAsync(request);

        Assert.True(result.IsAllowed);
        Assert.False(result.WasAlreadyRevealed);
        Assert.Null(result.ErrorCode);
        Assert.NotNull(result.Reveal);
        Assert.Equal(orgId, result.Reveal!.OrganisationId);
        Assert.Equal(employerUserId, result.Reveal.EmployerUserAccountId);
        Assert.Equal(profile.Id, result.Reveal.CandidateProfileId);
        Assert.Equal(jobId, result.Reveal.JobPostingId);
        Assert.Equal(CandidateContactRevealScope.PhoneEmail, result.Reveal.RevealScope);
        Assert.Equal(CandidateContactRevealReason.ShortlistFollowUp, result.Reveal.Reason);
        Assert.Equal(FixedNow, result.Reveal.RevealedAt);
        Assert.Equal(UnlockSource.FreeAllowance, result.Reveal.UnlockSource);
        Assert.Single(repository.Items);
    }

    [Fact]
    public async Task RevealContactAsync_WhenCandidateProfileNotUnlocked_DeniesWithContactRevealNotAllowed()
    {
        var repository = new InMemoryCandidateContactRevealRepository();
        var service = new CandidateContactRevealAccessService(repository, new FixedTimeProvider(FixedNow));

        var orgId = Guid.NewGuid();
        var employerUserId = Guid.NewGuid();
        var profile = CandidateProfile.Create(Guid.NewGuid(), "Candidate Priya");
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);

        var consent = CandidateConsent.Create(profile.Id, CandidateConsentPurpose.EmployerContact, "2026-10");
        consent.Grant(FixedNow.AddDays(-1));

        var request = new CandidateContactRevealAccessRequest(
            OrganisationId: orgId,
            EmployerUserAccountId: employerUserId,
            CandidateProfileId: profile.Id,
            IdempotencyKey: "reveal-no-unlock",
            CandidateProfile: profile,
            EmployerContactConsent: consent,
            CandidateUnlock: null);

        var result = await service.RevealContactAsync(request);

        Assert.False(result.IsAllowed);
        Assert.Equal(CandidateContactRevealErrorCodes.ContactRevealNotAllowed, result.ErrorCode);
        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task RevealContactAsync_EnforcesPrivacyConsentDiscoverabilityBlockAndWindowBeforeCommercialAccess()
    {
        var repository = new InMemoryCandidateContactRevealRepository();
        var service = new CandidateContactRevealAccessService(repository, new FixedTimeProvider(FixedNow));

        var orgId = Guid.NewGuid();
        var employerUserId = Guid.NewGuid();
        var profile = CandidateProfile.Create(Guid.NewGuid(), "Candidate Arjun");
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);

        var consent = CandidateConsent.Create(profile.Id, CandidateConsentPurpose.EmployerContact, "2026-10");
        consent.Grant(FixedNow.AddDays(-5));

        var unlock = OrganisationCandidateUnlock.Create(orgId, profile.Id, UnlockSource.PaidEntitlement);

        // 1. Unauthorised caller -> FORBIDDEN
        var forbidden = await service.RevealContactAsync(new CandidateContactRevealAccessRequest(
            orgId, employerUserId, profile.Id, "k-forbidden", profile, consent, unlock,
            IsAuthorizedOrganisationMember: false));
        Assert.False(forbidden.IsAllowed);
        Assert.Equal(CandidateContactRevealErrorCodes.Forbidden, forbidden.ErrorCode);

        // 2. Blocked relationship -> CONTACT_REVEAL_NOT_ALLOWED
        var blocked = await service.RevealContactAsync(new CandidateContactRevealAccessRequest(
            orgId, employerUserId, profile.Id, "k-blocked", profile, consent, unlock,
            IsBlocked: true));
        Assert.False(blocked.IsAllowed);
        Assert.Equal(CandidateContactRevealErrorCodes.ContactRevealNotAllowed, blocked.ErrorCode);

        // 3. Outside contact window -> OUTSIDE_CONTACT_WINDOW
        var outsideWindow = await service.RevealContactAsync(new CandidateContactRevealAccessRequest(
            orgId, employerUserId, profile.Id, "k-window", profile, consent, unlock,
            IsOutsideContactWindow: true));
        Assert.False(outsideWindow.IsAllowed);
        Assert.Equal(CandidateContactRevealErrorCodes.OutsideContactWindow, outsideWindow.ErrorCode);

        // 4. Contact unavailable -> CONTACT_NOT_AVAILABLE
        var unavailable = await service.RevealContactAsync(new CandidateContactRevealAccessRequest(
            orgId, employerUserId, profile.Id, "k-unavail", profile, consent, unlock,
            IsContactAvailable: false));
        Assert.False(unavailable.IsAllowed);
        Assert.Equal(CandidateContactRevealErrorCodes.ContactNotAvailable, unavailable.ErrorCode);

        // 5. Withdrawn consent -> CONTACT_REVEAL_NOT_ALLOWED
        consent.Withdraw(FixedNow.AddHours(-1));
        var withdrawn = await service.RevealContactAsync(new CandidateContactRevealAccessRequest(
            orgId, employerUserId, profile.Id, "k-withdrawn", profile, consent, unlock));
        Assert.False(withdrawn.IsAllowed);
        Assert.Equal(CandidateContactRevealErrorCodes.ContactRevealNotAllowed, withdrawn.ErrorCode);

        Assert.Empty(repository.Items);
    }

    [Fact]
    public async Task RevealContactAsync_PaidUnlock_RequiresEntitlementAndIsIdempotentOnRetry()
    {
        var repository = new InMemoryCandidateContactRevealRepository();
        var service = new CandidateContactRevealAccessService(repository, new FixedTimeProvider(FixedNow));

        var orgId = Guid.NewGuid();
        var employerUserId = Guid.NewGuid();
        var usageEventId = Guid.NewGuid();
        var profile = CandidateProfile.Create(Guid.NewGuid(), "Candidate Meera");
        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);

        var consent = CandidateConsent.Create(profile.Id, CandidateConsentPurpose.EmployerContact, "2026-10");
        consent.Grant(FixedNow.AddDays(-1));

        var paidUnlock = OrganisationCandidateUnlock.Create(orgId, profile.Id, UnlockSource.PaidEntitlement);

        // Denied when paid plan lacks CONTACT_REVEAL entitlement
        var denied = await service.RevealContactAsync(new CandidateContactRevealAccessRequest(
            orgId, employerUserId, profile.Id, "k-paid-denied", profile, consent, paidUnlock,
            IsPaidContactRevealEntitled: false));
        Assert.False(denied.IsAllowed);
        Assert.Equal(CandidateContactRevealErrorCodes.ContactRevealNotAllowed, denied.ErrorCode);

        // Allowed when entitled; idempotent on retry with same key
        var request = new CandidateContactRevealAccessRequest(
            orgId, employerUserId, profile.Id, "k-paid-ok", profile, consent, paidUnlock,
            EntitlementUsageEventId: usageEventId,
            IsPaidContactRevealEntitled: true);

        var first = await service.RevealContactAsync(request);
        var second = await service.RevealContactAsync(request);

        Assert.True(first.IsAllowed);
        Assert.False(first.WasAlreadyRevealed);
        Assert.True(second.IsAllowed);
        Assert.True(second.WasAlreadyRevealed);
        Assert.Equal(first.Reveal!.Id, second.Reveal!.Id);
        Assert.Equal(usageEventId, second.Reveal.EntitlementUsageEventId);
        Assert.Single(repository.Items);
    }

    [Fact]
    public void CandidateContactReveal_ContainsNoRawContactIdentityOrSecretFields()
    {
        var properties = typeof(CandidateContactReveal).GetProperties();
        foreach (var prop in properties)
        {
            var name = prop.Name.ToLowerInvariant();
            Assert.DoesNotContain("phone", name);
            Assert.DoesNotContain("email", name);
            Assert.DoesNotContain("aadhaar", name);
            Assert.DoesNotContain("pan", name);
            Assert.DoesNotContain("otp", name);
            Assert.DoesNotContain("token", name);
        }
    }
}
