using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Application.Features.E12.Apply;
using IndiaWorks.Application.Features.E12.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E12;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace IndiaWorks.Application.Tests.E12;

public sealed class ApplyTests
{
    private static readonly Guid OrgId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid CandidateProfileId = Guid.NewGuid();
    private static readonly Guid JobId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    private readonly Mock<ICandidateApplicationRepository> _appRepoMock = new();
    private readonly Mock<IJobPostingRepository> _jobRepoMock = new();
    private readonly Mock<ICandidateProfileRepository> _profileRepoMock = new();
    private readonly Mock<IJobApplicationReadinessService> _readinessServiceMock = new();
    private readonly Mock<ICandidateOccupationRepository> _occupationRepoMock = new();
    private readonly Mock<ICandidateWorkPreferenceRepository> _workPrefRepoMock = new();
    private readonly Mock<ICandidateLocationPreferenceRepository> _locPrefRepoMock = new();
    private readonly Mock<IJobSearchProjectionRepository> _projectionRepoMock = new();
    private readonly Mock<IPromotionPurchaseActivationService> _promotionServiceMock = new();
    private readonly Mock<IPromotionProductRepository> _productRepoMock = new();
    private readonly Mock<IOrganisationRepository> _orgRepoMock = new();

    private readonly ApplyJobWithPromotionBoostService _service;
    private readonly JobPosting _publishedJob;
    private readonly Organisation _organisation;
    private readonly CandidateProfile _candidateProfile;

    public ApplyTests()
    {
        _organisation = Organisation.Create("Acme Tech Solutions");
        _publishedJob = JobPosting.Create(_organisation.Id, "Senior .NET Developer", "Great role", EngagementMode.FullTime);
        _publishedJob.Submit();
        _publishedJob.Publish();

        _candidateProfile = CandidateProfile.Create(UserId, "Test Candidate");

        _orgRepoMock.Setup(r => r.GetByIdAsync(_organisation.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_organisation);
        _jobRepoMock.Setup(r => r.GetByIdAsync(_publishedJob.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_publishedJob);
        _profileRepoMock.Setup(r => r.GetByIdAsync(_candidateProfile.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_candidateProfile);

        _occupationRepoMock.Setup(r => r.GetByCandidateProfileIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CandidateOccupation>());
        _locPrefRepoMock.Setup(r => r.GetByCandidateProfileIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CandidateLocationPreference>());

        var relevanceService = new JobRelevanceScoringService(
            _profileRepoMock.Object,
            _occupationRepoMock.Object,
            _workPrefRepoMock.Object,
            _locPrefRepoMock.Object);

        var projectorService = new JobSearchProjectorService(
            _jobRepoMock.Object,
            _projectionRepoMock.Object,
            NullLogger<JobSearchProjectorService>.Instance);

        _service = new ApplyJobWithPromotionBoostService(
            _appRepoMock.Object,
            _jobRepoMock.Object,
            _profileRepoMock.Object,
            _readinessServiceMock.Object,
            relevanceService,
            projectorService,
            _promotionServiceMock.Object,
            _productRepoMock.Object,
            _orgRepoMock.Object,
            NullLogger<ApplyJobWithPromotionBoostService>.Instance);
    }

    [Fact]
    public async Task ApplyAsync_HappyPath_AppliesPromotionBoostCappedByProductAndCreatesApplication()
    {
        // Arrange
        _readinessServiceMock.Setup(r => r.PrepareAsync(It.IsAny<PrepareJobApplicationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobApplicationReadinessResult.Ready(
                Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), _publishedJob.Title, _organisation.Id));

        var promotionResult = PromotionPurchaseActivationResult.Success(
            new JobPromotionDto(Guid.NewGuid(), _publishedJob.Id, ProductId, DateTime.UtcNow, DateTime.UtcNow.AddDays(7), PromotionStatus.Active),
            boostAmount: 20.0,
            cap: 15.0);

        _promotionServiceMock.Setup(p => p.PurchaseAndActivatePromotionAsync(It.IsAny<PromotionPurchaseActivationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(promotionResult);

        var request = new ApplyJobWithPromotionBoostRequest(
            OrganisationId: _organisation.Id,
            CallerUserId: UserId,
            CandidateProfileId: _candidateProfile.Id,
            JobPostingId: _publishedJob.Id,
            PromotionProductId: ProductId);

        // Act
        var result = await _service.ApplyAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.True(result.IsApplied);
        Assert.True(result.IsEligible);
        Assert.True(result.PromotionApplied);
        Assert.NotNull(result.PromotionAppliedReason);
        Assert.Equal(15.0, result.PromotionBoostAmount); // Capped at 15.0
        Assert.NotNull(result.ApplicationId);

        _appRepoMock.Verify(r => r.AddAsync(It.IsAny<CandidateApplication>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ApplyAsync_WhenCandidateMissesPreferredExperienceOnly_ReturnsWarningAndAllowsApplication()
    {
        // Arrange: Soft mismatch: candidate misses preferred experience only
        var warnings = new[] { "Candidate does not meet preferred 3 years experience" };
        _readinessServiceMock.Setup(r => r.PrepareAsync(It.IsAny<PrepareJobApplicationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobApplicationReadinessResult.Ready(
                warnings, Array.Empty<string>(), Array.Empty<string>(), _publishedJob.Title, _organisation.Id));

        var request = new ApplyJobWithPromotionBoostRequest(
            OrganisationId: _organisation.Id,
            CallerUserId: UserId,
            CandidateProfileId: _candidateProfile.Id,
            JobPostingId: _publishedJob.Id,
            PromotionProductId: null);

        // Act
        var result = await _service.ApplyAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.True(result.IsApplied);
        Assert.NotNull(result.Warnings);
        Assert.Contains("Candidate does not meet preferred 3 years experience", result.Warnings);
        _appRepoMock.Verify(r => r.AddAsync(It.IsAny<CandidateApplication>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ApplyAsync_WhenJobRequiresBlockingCredentialCandidateLacks_ReturnsHardRequirementMissingAndNoApplication()
    {
        // Arrange: Job requires a blocking credential candidate lacks
        var hardBlocks = new[] { "Required heavy vehicle driver license missing." };
        _readinessServiceMock.Setup(r => r.PrepareAsync(It.IsAny<PrepareJobApplicationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobApplicationReadinessResult.Blocked(
                ApplicationErrorCodes.HardRequirementMissing,
                "Candidate lacks required credential.",
                hardBlocks,
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>()));

        var request = new ApplyJobWithPromotionBoostRequest(
            OrganisationId: _organisation.Id,
            CallerUserId: UserId,
            CandidateProfileId: _candidateProfile.Id,
            JobPostingId: _publishedJob.Id,
            PromotionProductId: ProductId);

        // Act
        var result = await _service.ApplyAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.False(result.IsEligible);
        Assert.Equal(ApplicationErrorCodes.HardRequirementMissing, result.ErrorCode);
        Assert.NotNull(result.HardGateFailures);
        Assert.Contains("Required heavy vehicle driver license missing.", result.HardGateFailures);
        Assert.False(result.PromotionApplied);

        _appRepoMock.Verify(r => r.AddAsync(It.IsAny<CandidateApplication>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ApplyAsync_WhenDuplicateApplicationExists_ReturnsExistingConflictWithoutSecondApplication()
    {
        // Arrange: Duplicate apply
        var existingApp = CandidateApplication.Create(_candidateProfile.Id, _publishedJob.Id);
        _appRepoMock.Setup(r => r.GetByCandidateAndJobAsync(_candidateProfile.Id, _publishedJob.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingApp);

        var request = new ApplyJobWithPromotionBoostRequest(
            OrganisationId: _organisation.Id,
            CallerUserId: UserId,
            CandidateProfileId: _candidateProfile.Id,
            JobPostingId: _publishedJob.Id,
            PromotionProductId: ProductId);

        // Act
        var result = await _service.ApplyAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.True(result.IsDuplicate);
        Assert.False(result.IsApplied);
        Assert.Equal(existingApp.Id, result.ApplicationId);

        _appRepoMock.Verify(r => r.AddAsync(It.IsAny<CandidateApplication>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ApplyAsync_WhenJobClosesBeforeSubmit_ReturnsJobNotOpenAndNoApplication()
    {
        // Arrange: Prepare succeeds then job is closed
        var closedJob = JobPosting.Create(_organisation.Id, "Closed Job", "Description", EngagementMode.FullTime);
        closedJob.Submit();
        closedJob.Publish();
        closedJob.Close();

        _jobRepoMock.Setup(r => r.GetByIdAsync(closedJob.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(closedJob);

        var request = new ApplyJobWithPromotionBoostRequest(
            OrganisationId: _organisation.Id,
            CallerUserId: UserId,
            CandidateProfileId: _candidateProfile.Id,
            JobPostingId: closedJob.Id,
            PromotionProductId: null);

        // Act
        var result = await _service.ApplyAsync(request);

        // Assert
        Assert.False(result.Success);
        Assert.Equal("JOB_NOT_OPEN", result.ErrorCode);

        _appRepoMock.Verify(r => r.AddAsync(It.IsAny<CandidateApplication>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PrepareAsync_HappyPath_ReturnsReadinessAndRelevanceWithoutCreatingApplication()
    {
        // Arrange
        _readinessServiceMock.Setup(r => r.PrepareAsync(It.IsAny<PrepareJobApplicationRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(JobApplicationReadinessResult.Ready(
                Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), _publishedJob.Title, _organisation.Id));

        var request = new ApplyJobWithPromotionBoostRequest(
            OrganisationId: _organisation.Id,
            CallerUserId: UserId,
            CandidateProfileId: _candidateProfile.Id,
            JobPostingId: _publishedJob.Id,
            PromotionProductId: null);

        // Act
        var result = await _service.PrepareAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.True(result.IsEligible);
        Assert.Equal(_publishedJob.Title, result.JobTitle);
        Assert.False(result.IsApplied);

        _appRepoMock.Verify(r => r.AddAsync(It.IsAny<CandidateApplication>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ApplyAsync_WhenInputValidationFails_ReturnsValidationFailed()
    {
        var res1 = await _service.ApplyAsync(new ApplyJobWithPromotionBoostRequest(Guid.Empty, UserId, CandidateProfileId, JobId, null));
        Assert.False(res1.Success);
        Assert.Equal("VALIDATION_FAILED", res1.ErrorCode);

        var res2 = await _service.ApplyAsync(new ApplyJobWithPromotionBoostRequest(OrgId, UserId, Guid.Empty, JobId, null));
        Assert.False(res2.Success);
        Assert.Equal("VALIDATION_FAILED", res2.ErrorCode);

        var res3 = await _service.ApplyAsync(new ApplyJobWithPromotionBoostRequest(OrgId, UserId, CandidateProfileId, Guid.Empty, null));
        Assert.False(res3.Success);
        Assert.Equal("VALIDATION_FAILED", res3.ErrorCode);
    }
}
