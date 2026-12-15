using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

/// <summary>
/// IW8-120: purpose/version/status/timestamp behaviour for candidate consent plus the approved
/// PRIVATE / APPLIED_ONLY / SEARCHABLE_VERIFIED_EMPLOYERS discoverability values.
/// </summary>
public sealed class CandidateConsentTests
{
    private static readonly DateTime GrantedAt = new(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime LaterAt = new(2026, 10, 2, 9, 0, 0, DateTimeKind.Utc);

    // ---------- Create ----------

    [Fact]
    public void Create_WithValidInput_StartsPendingWithPurposeNoticeVersionAndTimestamps()
    {
        var profileId = Guid.NewGuid();

        var consent = CandidateConsent.Create(
            profileId,
            CandidateConsentPurpose.TalentPoolDiscovery,
            "  2026-10  ",
            source: "  ProfileWizard  ");

        Assert.NotEqual(Guid.Empty, consent.Id);
        Assert.Equal(profileId, consent.CandidateProfileId);
        Assert.Equal(CandidateConsentPurpose.TalentPoolDiscovery, consent.Purpose);
        Assert.Equal("2026-10", consent.NoticeVersion);
        Assert.Equal(CandidateConsentStatus.Pending, consent.Status);
        Assert.Equal("ProfileWizard", consent.Source);
        Assert.Null(consent.GrantedAt);
        Assert.Null(consent.WithdrawnAt);
        Assert.Null(consent.ExpiresAt);
        Assert.True(consent.CreatedAt <= DateTime.UtcNow);
        Assert.Null(consent.UpdatedAt);
    }

    [Fact]
    public void Create_DoesNotGrantConsentImplicitly()
    {
        var consent = CandidateConsent.Create(
            Guid.NewGuid(), CandidateConsentPurpose.EmployerContact, "2026-10");

        Assert.False(consent.IsGrantedFor("2026-10", DateTime.UtcNow));
    }

    [Fact]
    public void Create_WithEmptyCandidateProfileId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => CandidateConsent.Create(
            Guid.Empty, CandidateConsentPurpose.EmployerContact, "2026-10"));

        Assert.Equal("candidateProfileId", ex.ParamName);
    }

    [Fact]
    public void Create_WithUndefinedPurpose_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CandidateConsent.Create(
            Guid.NewGuid(), (CandidateConsentPurpose)99, "2026-10"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithoutNoticeVersion_ThrowsArgumentException(string? noticeVersion)
    {
        Assert.ThrowsAny<ArgumentException>(() => CandidateConsent.Create(
            Guid.NewGuid(), CandidateConsentPurpose.EmployerContact, noticeVersion!));
    }

    [Fact]
    public void Create_WithOverlongNoticeVersion_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CandidateConsent.Create(
            Guid.NewGuid(), CandidateConsentPurpose.EmployerContact, new string('v', 31)));
    }

    [Fact]
    public void Create_WithOverlongSource_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CandidateConsent.Create(
            Guid.NewGuid(), CandidateConsentPurpose.EmployerContact, "2026-10", source: new string('s', 31)));
    }

    [Fact]
    public void Create_WithLocalKindExpiry_ThrowsArgumentException()
    {
        var local = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Local);

        var ex = Assert.Throws<ArgumentException>(() => CandidateConsent.Create(
            Guid.NewGuid(), CandidateConsentPurpose.EmployerContact, "2026-10", expiresAt: local));

        Assert.Equal("expiresAt", ex.ParamName);
    }

    // ---------- Grant ----------

    [Fact]
    public void Grant_RecordsGrantedStatusAndTimestamp()
    {
        var consent = CreatePending();

        consent.Grant(GrantedAt);

        Assert.Equal(CandidateConsentStatus.Granted, consent.Status);
        Assert.Equal(GrantedAt, consent.GrantedAt);
        Assert.Null(consent.WithdrawnAt);
        Assert.Equal(GrantedAt, consent.UpdatedAt);
    }

    [Fact]
    public void Grant_AfterWithdrawal_ClearsWithdrawalAndReactivatesConsent()
    {
        var consent = CreatePending();
        consent.Grant(GrantedAt);
        consent.Withdraw(LaterAt);

        consent.Grant(LaterAt.AddDays(1));

        Assert.Equal(CandidateConsentStatus.Granted, consent.Status);
        Assert.Null(consent.WithdrawnAt);
        Assert.Equal(LaterAt.AddDays(1), consent.GrantedAt);
    }

    [Fact]
    public void Grant_AtOrAfterExpiry_ThrowsArgumentException()
    {
        var consent = CandidateConsent.Create(
            Guid.NewGuid(), CandidateConsentPurpose.TalentPoolDiscovery, "2026-10", expiresAt: LaterAt);

        var ex = Assert.Throws<ArgumentException>(() => consent.Grant(LaterAt));

        Assert.Equal("grantedAt", ex.ParamName);
        Assert.Equal(CandidateConsentStatus.Pending, consent.Status);
    }

    [Fact]
    public void Grant_WithDefaultTimestamp_ThrowsArgumentException()
    {
        var consent = CreatePending();

        var ex = Assert.Throws<ArgumentException>(() => consent.Grant(default));

        Assert.Equal("grantedAt", ex.ParamName);
    }

    // ---------- Withdraw ----------

    [Fact]
    public void Withdraw_RecordsWithdrawnStatusAndTimestampWhilePreservingGrant()
    {
        var consent = CreatePending();
        consent.Grant(GrantedAt);

        consent.Withdraw(LaterAt);

        Assert.Equal(CandidateConsentStatus.Withdrawn, consent.Status);
        Assert.Equal(LaterAt, consent.WithdrawnAt);
        Assert.Equal(GrantedAt, consent.GrantedAt);
    }

    [Fact]
    public void Withdraw_BeforeGrant_ThrowsArgumentException()
    {
        var consent = CreatePending();
        consent.Grant(LaterAt);

        var ex = Assert.Throws<ArgumentException>(() => consent.Withdraw(GrantedAt));

        Assert.Equal("withdrawnAt", ex.ParamName);
        Assert.Equal(CandidateConsentStatus.Granted, consent.Status);
    }

    [Fact]
    public void Withdraw_IsIdempotent()
    {
        var consent = CreatePending();
        consent.Grant(GrantedAt);
        consent.Withdraw(LaterAt);

        consent.Withdraw(LaterAt.AddHours(1));

        Assert.Equal(CandidateConsentStatus.Withdrawn, consent.Status);
        Assert.Equal(LaterAt, consent.WithdrawnAt);
    }

    // ---------- Expire / SetExpiry ----------

    [Fact]
    public void Expire_WithExpiryConfigured_MarksExpired()
    {
        var consent = CandidateConsent.Create(
            Guid.NewGuid(), CandidateConsentPurpose.TalentPoolDiscovery, "2026-10", expiresAt: LaterAt.AddDays(30));
        consent.Grant(GrantedAt);

        consent.Expire(LaterAt);

        Assert.Equal(CandidateConsentStatus.Expired, consent.Status);
        Assert.Equal(LaterAt, consent.UpdatedAt);
    }

    [Fact]
    public void Expire_WithoutExpiryTimestamp_ThrowsInvalidOperationException()
    {
        var consent = CreatePending();
        consent.Grant(GrantedAt);

        Assert.Throws<InvalidOperationException>(() => consent.Expire(LaterAt));
    }

    [Fact]
    public void SetExpiry_BeforeOrEqualToGrant_ThrowsArgumentException()
    {
        var consent = CreatePending();
        consent.Grant(LaterAt);

        Assert.Throws<ArgumentException>(() => consent.SetExpiry(LaterAt));
        Assert.Null(consent.ExpiresAt);
    }

    // ---------- IsGrantedFor ----------

    [Fact]
    public void IsGrantedFor_GrantedConsentForMatchingNoticeVersion_ReturnsTrue()
    {
        var consent = CreatePending();
        consent.Grant(GrantedAt);

        Assert.True(consent.IsGrantedFor("2026-10", LaterAt));
        Assert.True(consent.IsGrantedFor("  2026-10  ", LaterAt));
    }

    [Fact]
    public void IsGrantedFor_DifferentNoticeVersion_ReturnsFalse()
    {
        var consent = CreatePending();
        consent.Grant(GrantedAt);

        Assert.False(consent.IsGrantedFor("2027-01", LaterAt));
    }

    [Fact]
    public void IsGrantedFor_ExpiredConsent_ReturnsFalse()
    {
        var consent = CandidateConsent.Create(
            Guid.NewGuid(), CandidateConsentPurpose.EmployerContact, "2026-10", expiresAt: LaterAt);
        consent.Grant(GrantedAt);

        Assert.True(consent.IsGrantedFor("2026-10", GrantedAt));
        Assert.False(consent.IsGrantedFor("2026-10", LaterAt));
        Assert.False(consent.IsGrantedFor("2026-10", LaterAt.AddDays(1)));
    }

    [Fact]
    public void IsGrantedFor_PendingOrWithdrawnConsent_ReturnsFalse()
    {
        var consent = CreatePending();
        Assert.False(consent.IsGrantedFor("2026-10", LaterAt));

        consent.Grant(GrantedAt);
        consent.Withdraw(LaterAt);

        Assert.False(consent.IsGrantedFor("2026-10", LaterAt));
    }

    [Fact]
    public void IsGrantedFor_BeforeGrantInstant_ReturnsFalse()
    {
        var consent = CreatePending();
        consent.Grant(LaterAt);

        Assert.False(consent.IsGrantedFor("2026-10", GrantedAt));
    }

    // ---------- Discoverability (approved PRIVATE / APPLIED_ONLY / SEARCHABLE_VERIFIED_EMPLOYERS) ----------

    [Fact]
    public void CandidateDiscoverability_ExposesExactlyTheApprovedValues()
    {
        var values = Enum.GetNames<CandidateDiscoverability>();

        Assert.Equal(
            new[] { "Private", "AppliedJobsOnly", "SearchableVerifiedEmployers" },
            values);
    }

    [Fact]
    public void CandidateProfile_Create_DefaultsToAppliedJobsOnlyDiscoverability()
    {
        var profile = CandidateProfile.Create(Guid.NewGuid());

        Assert.Equal(CandidateDiscoverability.AppliedJobsOnly, profile.DiscoverabilityStatus);
        Assert.False(profile.IsSearchableByVerifiedEmployers());
    }

    [Fact]
    public void SetDiscoverability_SearchableVerifiedEmployers_MarksProfileSearchable()
    {
        var profile = CandidateProfile.Create(Guid.NewGuid());

        profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);

        Assert.Equal(CandidateDiscoverability.SearchableVerifiedEmployers, profile.DiscoverabilityStatus);
        Assert.True(profile.IsSearchableByVerifiedEmployers());
    }

    [Fact]
    public void SetDiscoverability_PrivateOrAppliedJobsOnly_IsNotSearchable()
    {
        var profile = CandidateProfile.Create(Guid.NewGuid());

        profile.SetDiscoverability(CandidateDiscoverability.Private);
        Assert.False(profile.IsSearchableByVerifiedEmployers());

        profile.SetDiscoverability(CandidateDiscoverability.AppliedJobsOnly);
        Assert.False(profile.IsSearchableByVerifiedEmployers());
    }

    [Fact]
    public void SetDiscoverability_WithUndefinedValue_ThrowsArgumentOutOfRangeException()
    {
        var profile = CandidateProfile.Create(Guid.NewGuid());

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            profile.SetDiscoverability((CandidateDiscoverability)42));

        Assert.Equal(CandidateDiscoverability.AppliedJobsOnly, profile.DiscoverabilityStatus);
    }

    private static CandidateConsent CreatePending() => CandidateConsent.Create(
        Guid.NewGuid(), CandidateConsentPurpose.EmployerContact, "2026-10");
}
