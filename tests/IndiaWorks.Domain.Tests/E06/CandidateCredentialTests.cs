using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

public sealed class CandidateCredentialTests
{
    [Fact]
    public void Create_WithTypeOnly_SetsStructuredDefaults()
    {
        var profileId = Guid.NewGuid();

        var credential = CandidateCredential.Create(profileId, credentialTypeId: 42);

        Assert.NotEqual(Guid.Empty, credential.Id);
        Assert.Equal(profileId, credential.CandidateProfileId);
        Assert.Equal(42, credential.CredentialTypeId);
        Assert.Null(credential.Issuer);
        Assert.Null(credential.IssueDate);
        Assert.Null(credential.ExpiryDate);
        Assert.Null(credential.CredentialNumberEncrypted);
        Assert.Null(credential.CredentialNumberHash);
        Assert.Null(credential.MaskedDisplay);
        Assert.Equal(VerificationStatus.Unverified, credential.VerificationStatus);
        Assert.Null(credential.VerifiedAt);
        Assert.True(credential.CreatedAt <= DateTime.UtcNow);
        Assert.Null(credential.UpdatedAt);
    }

    [Fact]
    public void Create_WithIssuerAndDates_NormalisesIssuerAndStoresDates()
    {
        var issue = new DateOnly(2020, 4, 1);
        var expiry = new DateOnly(2030, 3, 31);

        var credential = CandidateCredential.Create(
            Guid.NewGuid(),
            credentialTypeId: 7,
            issuer: "  State Nursing Council  ",
            issueDate: issue,
            expiryDate: expiry,
            verificationStatus: VerificationStatus.Verified);

        Assert.Equal("State Nursing Council", credential.Issuer);
        Assert.Equal(issue, credential.IssueDate);
        Assert.Equal(expiry, credential.ExpiryDate);
        Assert.Equal(VerificationStatus.Verified, credential.VerificationStatus);
        Assert.NotNull(credential.VerifiedAt);
    }

    [Fact]
    public void IsExpired_ComparesExpiryDateToSuppliedDate()
    {
        var credential = CandidateCredential.Create(
            Guid.NewGuid(), 3, issueDate: new DateOnly(2020, 1, 1), expiryDate: new DateOnly(2025, 1, 1));

        Assert.True(credential.IsExpired(new DateOnly(2026, 1, 1)));
        Assert.False(credential.IsExpired(new DateOnly(2024, 12, 31)));
        Assert.False(credential.IsExpired(new DateOnly(2025, 1, 1)));
    }

    [Fact]
    public void IsExpired_WithoutExpiryDate_IsNeverExpired()
    {
        var credential = CandidateCredential.Create(Guid.NewGuid(), 3);

        Assert.False(credential.IsExpired(new DateOnly(2200, 1, 1)));
    }

    [Fact]
    public void SetIssuer_WithNull_ClearsIssuer()
    {
        var credential = CandidateCredential.Create(Guid.NewGuid(), 3, issuer: "Board");

        credential.SetIssuer(null);

        Assert.Null(credential.Issuer);
        Assert.NotNull(credential.UpdatedAt);
    }

    [Fact]
    public void SetDates_RejectsExpiryBeforeIssueAndKeepsPreviousValues()
    {
        var credential = CandidateCredential.Create(
            Guid.NewGuid(), 3, issueDate: new DateOnly(2020, 1, 1), expiryDate: new DateOnly(2025, 1, 1));

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            credential.SetDates(new DateOnly(2024, 1, 1), new DateOnly(2023, 1, 1)));

        Assert.Equal("expiryDate", ex.ParamName);
        Assert.Equal(new DateOnly(2020, 1, 1), credential.IssueDate);
        Assert.Equal(new DateOnly(2025, 1, 1), credential.ExpiryDate);
        Assert.Null(credential.UpdatedAt);
    }

    [Fact]
    public void SetProtectedNumber_StoresHashEncryptedValueAndMaskedDisplay()
    {
        var credential = CandidateCredential.Create(Guid.NewGuid(), 3);
        var hash = new byte[32];
        var encrypted = new byte[] { 1, 2, 3 };

        credential.SetProtectedNumber(hash, encrypted, " XXXX1234 ");

        Assert.Equal(hash, credential.CredentialNumberHash);
        Assert.Equal(encrypted, credential.CredentialNumberEncrypted);
        Assert.Equal("XXXX1234", credential.MaskedDisplay);
    }

    [Fact]
    public void ClearProtectedNumber_RemovesAllProtectedValues()
    {
        var credential = CandidateCredential.Create(Guid.NewGuid(), 3);
        credential.SetProtectedNumber(new byte[32], new byte[] { 9 }, "XXXX9999");

        credential.ClearProtectedNumber();

        Assert.Null(credential.CredentialNumberHash);
        Assert.Null(credential.CredentialNumberEncrypted);
        Assert.Null(credential.MaskedDisplay);
    }

    [Fact]
    public void SetVerificationStatus_ToNonVerified_ClearsVerifiedAt()
    {
        var credential = CandidateCredential.Create(
            Guid.NewGuid(), 3, verificationStatus: VerificationStatus.Verified);
        Assert.NotNull(credential.VerifiedAt);

        credential.SetVerificationStatus(VerificationStatus.Rejected);

        Assert.Equal(VerificationStatus.Rejected, credential.VerificationStatus);
        Assert.Null(credential.VerifiedAt);
    }

    [Fact]
    public void MarkVerified_SetsStatusAndTimestamp()
    {
        var verifiedAt = new DateTime(2026, 2, 2, 10, 30, 0, DateTimeKind.Utc);
        var credential = CandidateCredential.Create(Guid.NewGuid(), 3);

        credential.MarkVerified(verifiedAt);

        Assert.Equal(VerificationStatus.Verified, credential.VerificationStatus);
        Assert.Equal(verifiedAt, credential.VerifiedAt);
    }

    [Fact]
    public void Create_WithEmptyCandidateProfileId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateCredential.Create(Guid.Empty, credentialTypeId: 1));

        Assert.Equal("candidateProfileId", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositiveCredentialTypeId_ThrowsArgumentOutOfRangeException(long credentialTypeId)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateCredential.Create(Guid.NewGuid(), credentialTypeId));

        Assert.Equal("credentialTypeId", ex.ParamName);
    }

    [Fact]
    public void Create_WithExpiryBeforeIssue_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateCredential.Create(
                Guid.NewGuid(), 1, issueDate: new DateOnly(2025, 6, 1), expiryDate: new DateOnly(2025, 5, 1)));

        Assert.Equal("expiryDate", ex.ParamName);
    }

    [Fact]
    public void Create_WithOverlongIssuer_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateCredential.Create(Guid.NewGuid(), 1, issuer: new string('A', 201)));

        Assert.Equal("issuer", ex.ParamName);
    }

    [Fact]
    public void SetProtectedNumber_WithEmptyHash_ThrowsArgumentException()
    {
        var credential = CandidateCredential.Create(Guid.NewGuid(), 1);

        var ex = Assert.Throws<ArgumentException>(() => credential.SetProtectedNumber([]));

        Assert.Equal("hash", ex.ParamName);
    }

    [Fact]
    public void SetProtectedNumber_WithWrongHashLength_ThrowsArgumentOutOfRangeException()
    {
        var credential = CandidateCredential.Create(Guid.NewGuid(), 1);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => credential.SetProtectedNumber(new byte[16]));

        Assert.Equal("hash", ex.ParamName);
        Assert.Null(credential.CredentialNumberHash);
    }

    [Fact]
    public void SetProtectedNumber_WithOverlongMaskedDisplay_ThrowsArgumentOutOfRangeException()
    {
        var credential = CandidateCredential.Create(Guid.NewGuid(), 1);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            credential.SetProtectedNumber(new byte[32], maskedDisplay: new string('X', 51)));

        Assert.Equal("maskedDisplay", ex.ParamName);
    }

    [Fact]
    public void MultipleCredentials_ForSameProfileAndType_AreIndependentRecords()
    {
        var profileId = Guid.NewGuid();

        var credentials = new List<CandidateCredential>
        {
            CandidateCredential.Create(profileId, 5, issuer: "Authority A", expiryDate: new DateOnly(2027, 1, 1)),
            CandidateCredential.Create(profileId, 5, issuer: "Authority B", expiryDate: new DateOnly(2028, 1, 1))
        };

        Assert.Equal(2, credentials.Select(c => c.Id).Distinct().Count());
        Assert.All(credentials, c => Assert.Equal(profileId, c.CandidateProfileId));
        Assert.All(credentials, c => Assert.Equal(5, c.CredentialTypeId));
        Assert.Equal(new[] { "Authority A", "Authority B" }, credentials.Select(c => c.Issuer).ToArray());
    }
}
