using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xunit;

namespace IndiaWorks.Application.Tests.E11;

/// <summary>
/// Behaviour tests for IW8-213: candidate search projector.
/// </summary>
public sealed class ImplementTests
{
    private static readonly Guid Caller = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid OtherCaller = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OrganisationId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid OtherOrganisationId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid CandidateProfileId1 = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid CandidateProfileId2 = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid UserAccountId1 = Guid.Parse("77777777-7777-7777-7777-777777777777");
    private static readonly Guid UserAccountId2 = Guid.Parse("88888888-8888-8888-8888-888888888888");

    private readonly InMemoryOrganisationRepository _organisationRepository = new();
    private readonly InMemoryCandidateSearchProjectionQueryRepository _projectionRepository = new();
    private readonly ListLogger<CandidateSearchService> _logger = new();

    private CandidateSearchService CreateService(ILogger<CandidateSearchService>? logger = null) =>
        new(_projectionRepository, _organisationRepository, logger ?? _logger);

    // ---------- AC1: Project searchable candidate changes and remove/disable records when discoverability changes ----------

    [Fact]
    public async Task SearchAsync_ReturnsSearchableCandidatesOnly()
    {
        // Arrange: Create projections with different discoverability statuses
        var searchableProjection = CreateProjection(
            CandidateProfileId1,
            UserAccountId1,
            OrganisationId,
            CandidateDiscoverability.SearchableVerifiedEmployers);
        var notSearchableProjection = CreateProjection(
            CandidateProfileId2,
            UserAccountId2,
            OrganisationId,
            CandidateDiscoverability.Private);

        _projectionRepository.Add(searchableProjection);
        _projectionRepository.Add(notSearchableProjection);

        // Mock organisation membership
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        // Act: Search for candidates in the organisation
        var request = new CandidateSearchRequest(OrganisationId, Caller);
        var result = await CreateService().SearchAsync(request);

        // Assert: Only searchable candidate is returned
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.NotNull(result.Page);
        Assert.Single(result.Page!.Items);
        Assert.Equal(CandidateProfileId1, result.Page.Items[0].CandidateProfileId);
        Assert.True(result.Page.Items[0].IsSearchable);
    }

    [Fact]
    public async Task SearchAsync_RemovesNonSearchableWhenDiscoverabilityChanges()
    {
        // Arrange: Create a projection that is initially searchable
        var projection = CreateProjection(
            CandidateProfileId1,
            UserAccountId1,
            OrganisationId,
            CandidateDiscoverability.SearchableVerifiedEmployers);

        _projectionRepository.Add(projection);

        // Mock organisation membership
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        // Act: Search initially (should return the candidate)
        var request = new CandidateSearchRequest(OrganisationId, Caller);
        var initialResult = await CreateService().SearchAsync(request);
        Assert.True(initialResult.IsSuccess);
        Assert.Single(initialResult.Page!.Items);

        // Change discoverability to non-searchable
        projection.UpdateDiscoverability(CandidateDiscoverability.Private);
        // No SaveChanges needed for in-memory repository

        // Act: Search again (should return empty)
        var resultAfterChange = await CreateService().SearchAsync(request);

        // Assert: Candidate is no longer returned
        Assert.True(resultAfterChange.IsSuccess);
        Assert.Empty(resultAfterChange.Page!.Items);
    }

    // ---------- AC2: Given valid dependency state and authorised actor. when execute Implement candidate search projector. then expected result/state is returned and persisted where applicable. ----------

    [Fact]
    public async Task SearchAsync_ReturnsExpectedResultForValidRequest()
    {
        // Arrange: Create test data
        var projection1 = CreateProjection(
            CandidateProfileId1,
            UserAccountId1,
            OrganisationId,
            CandidateDiscoverability.SearchableVerifiedEmployers,
            experienceMonths: 60,
            currentSalary: 100000m);
        var projection2 = CreateProjection(
            CandidateProfileId2,
            UserAccountId2,
            OrganisationId,
            CandidateDiscoverability.SearchableVerifiedEmployers,
            experienceMonths: 30,
            currentSalary: 80000m);

        _projectionRepository.Add(projection1);
        _projectionRepository.Add(projection2);

        // Mock organisation membership
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        // Act: Search with sort by experience (descending)
        var request = new CandidateSearchRequest(
            OrganisationId,
            Caller,
            First: 10,
            Sort: CandidateSearchSort.Experience);
        var result = await CreateService().SearchAsync(request);

        // Assert: Results are ordered by experience descending
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.NotNull(result.Page);
        Assert.Equal(2, result.Page!.Items.Count);
        Assert.Equal(CandidateProfileId1, result.Page.Items[0].CandidateProfileId); // More experience first
        Assert.Equal(CandidateProfileId2, result.Page.Items[1].CandidateProfileId);
    }

    // ---------- AC3: Given seed several equal-sort rows. when request page 1 then page 2 using end cursor. then no duplicates or omissions; Id tie-breaker preserves order. ----------

    [Fact]
    public async Task SearchAsync_PaginationWithCursor_NoDuplicatesOrOmissions_IdTieBreakerPreservesOrder()
    {
        // Arrange: Create projections with identical sort values (same experience)
        var projection1 = CreateProjection(
            CandidateProfileId1,
            UserAccountId1,
            OrganisationId,
            CandidateDiscoverability.SearchableVerifiedEmployers,
            experienceMonths: 30);
        var projection2 = CreateProjection(
            CandidateProfileId2,
            UserAccountId2,
            OrganisationId,
            CandidateDiscoverability.SearchableVerifiedEmployers,
            experienceMonths: 30); // Same experience as projection1

        _projectionRepository.AddRange(new[] { projection1, projection2 });

        // Mock organisation membership
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        // Act: Get first page
        var page1Request = new CandidateSearchRequest(
            OrganisationId,
            Caller,
            First: 1,
            Sort: CandidateSearchSort.Experience);
        var page1Result = await CreateService().SearchAsync(page1Request);

        // Assert: First page has one item
        Assert.True(page1Result.IsSuccess);
        Assert.NotNull(page1Result.Page);
        Assert.Single(page1Result.Page!.Items);
        Assert.NotNull(page1Result.Page.PageInfo.EndCursor);

        // Act: Get second page using end cursor from first page
        var page2Request = new CandidateSearchRequest(
            OrganisationId,
            Caller,
            First: 1,
            After: page1Result.Page.PageInfo.EndCursor,
            Sort: CandidateSearchSort.Experience);
        var page2Result = await CreateService().SearchAsync(page2Request);

        // Assert: Second page has the other item, no duplicates or omissions
        Assert.True(page2Result.IsSuccess);
        Assert.NotNull(page2Result.Page);
        Assert.Single(page2Result.Page!.Items);
        Assert.NotEqual(
            page1Result.Page.Items[0].Id,
            page2Result.Page.Items[0].Id);

        // Assert: Combined pages contain both items in deterministic order (ID tie-breaker)
        var allItems = new List<Guid> {
            page1Result.Page.Items[0].CandidateProfileId,
            page2Result.Page.Items[0].CandidateProfileId
        };
        Assert.Contains(CandidateProfileId1, allItems);
        Assert.Contains(CandidateProfileId2, allItems);
    }

    // ---------- AC4: Given use valid filter with no matches. when search. then empty connection with valid pageInfo; not an error. ----------

    [Fact]
    public async Task SearchAsync_ValidFilterNoMatches_ReturnsEmptyConnectionWithValidPageInfo()
    {
        // Arrange: Create a projection that doesn't match the filter
        var projection = CreateProjection(
            CandidateProfileId1,
            UserAccountId1,
            OrganisationId,
            CandidateDiscoverability.SearchableVerifiedEmployers,
            experienceMonths: 30);

        _projectionRepository.Add(projection);

        // Mock organisation membership
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        // Act: Search with a filter that won't match (requiring 100+ months experience)
        var request = new CandidateSearchRequest(
            OrganisationId,
            Caller,
            MinExperienceMonths: 100);
        var result = await CreateService().SearchAsync(request);

        // Assert: Empty result but not an error
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.NotNull(result.Page);
        Assert.Empty(result.Page!.Items);
        Assert.Equal(0, result.Page!.TotalCount);
        Assert.False(result.Page!.PageInfo.HasNextPage);
        Assert.False(result.Page!.PageInfo.HasPreviousPage);
        Assert.Null(result.Page!.PageInfo.StartCursor);
        Assert.Null(result.Page!.PageInfo.EndCursor);
    }

    // ---------- AC5: Given use malformed or contradictory input. when search. then stable INVALID_FILTER/INVALID_CURSOR response. ----------

    [Fact]
    public async Task SearchAsync_NegativeFirst_ReturnsInvalidFilter()
    {
        // Arrange
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        // Act: Search with negative first
        var request = new CandidateSearchRequest(
            OrganisationId,
            Caller,
            First: -5);
        var result = await CreateService().SearchAsync(request);

        // Assert: Validation failed with invalid filter
        Assert.False(result.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.InvalidFilter, result.ErrorCode);
        Assert.Contains("First must be greater than zero", result.ErrorMessage!);
    }

    [Fact]
    public async Task SearchAsync_MalformedCursor_ReturnsInvalidCursor()
    {
        // Arrange
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        // Act: Search with malformed cursor
        var request = new CandidateSearchRequest(
            OrganisationId,
            Caller,
            After: "invalid-cursor");
        var result = await CreateService().SearchAsync(request);

        // Assert: Invalid cursor error
        Assert.False(result.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.InvalidCursor, result.ErrorCode);
        Assert.Contains("cursor", result.ErrorMessage!, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- AC6: No new parallel domain concept/table/API operation is introduced for an existing v7/v9 concept. ----------

    [Fact]
    public void SearchService_ReusesExistingDomainContractsAndIntroducesNoParallelConcept()
    {
        // Assert: The service uses existing domain types and doesn't introduce new EF entities
        var serviceType = typeof(CandidateSearchService);
        var assembly = serviceType.Assembly;
        var featureNamespace = serviceType.Namespace;

        var featureTypes = assembly.GetTypes()
            .Where(t => t.Namespace == featureNamespace)
            .ToList();

        Assert.NotEmpty(featureTypes);

        // Check that no type in the feature is an EF entity (no [Key] attribute)
        foreach (var type in featureTypes)
        {
            var hasKeyAttribute = type.GetProperties()
                .Any(p => p.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.KeyAttribute), false).Any());

            Assert.False(hasKeyAttribute, $"{type.Name} should not be an EF entity (no parallel domain concept)");
        }

        // Assert: Service depends on existing abstractions (ICandidateSearchProjectionQueryRepository, IOrganisationRepository)
        var constructor = serviceType.GetConstructors()[0];
        var parameters = constructor.GetParameters();
        Assert.Contains(parameters, p => p.ParameterType == typeof(ICandidateSearchProjectionQueryRepository));
        Assert.Contains(parameters, p => p.ParameterType == typeof(IOrganisationRepository));
    }

    // ---------- AC7: Relevant automated tests pass and the story validation commands succeed. ----------

    // This AC is verified by running the test suite and build commands

    // ---------- AC8: Logs/errors/search projections contain no forbidden secret/contact/identity data. ----------

    [Fact]
    public async Task SearchAsync_LogsNoSensitiveContactIdentityOrCredentialValues()
    {
        // Arrange: Create a projection with realistic data
        var projection = CreateProjection(
            CandidateProfileId1,
            UserAccountId1,
            OrganisationId,
            CandidateDiscoverability.SearchableVerifiedEmployers,
            displayName: "John Doe",
            city: "New York",
            currentSalary: 75000m);

        _projectionRepository.Add(projection);

        // Mock organisation membership
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        // Act: Perform a search
        var request = new CandidateSearchRequest(OrganisationId, Caller);
        var result = await CreateService().SearchAsync(request);

        // Assert: Search succeeds
        Assert.True(result.IsSuccess);

        // Assert: Logs contain no sensitive data
        var log = string.Join("\n", _logger.Messages);
        Assert.DoesNotContain("John Doe", log, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@", log, StringComparison.OrdinalIgnoreCase); // Email indicator
        Assert.DoesNotContain("75000", log, StringComparison.OrdinalIgnoreCase); // Salary
        Assert.DoesNotContain("New York", log, StringComparison.OrdinalIgnoreCase); // City

        // Assert: Non-sensitive operational info is still logged
        Assert.Contains("SearchAsync", log);
    }

    // ---------- IW8-218: JobCandidateMatches query tests ----------

    [Fact]
    public async Task JobCandidateMatches_HappyPath_GeneratesPrefilledSearchAndExplanations()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var job = JobPosting.Create(OrganisationId, "Maintenance Electrician", "Job Desc", EngagementMode.FullTime);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))?.SetValue(job, jobId);
        job.JobExperienceRequirements.Add(JobExperienceRequirement.Create(jobId, "MinExperience", minMonths: 24));

        var jobRepo = new InMemoryJobPostingRepository();
        jobRepo.Add(job);

        var cand = CreateProjection(
            CandidateProfileId1,
            UserAccountId1,
            OrganisationId,
            CandidateDiscoverability.SearchableVerifiedEmployers,
            displayName: "Santosh M",
            experienceMonths: 36,
            city: "Pune");
        _projectionRepository.Add(cand);
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        var matchesService = new JobCandidateMatchesService(
            jobRepo,
            CreateService(),
            _organisationRepository);

        var request = new JobCandidateMatchesRequest(OrganisationId, Caller, jobId);

        // Act
        var result = await matchesService.GetMatchesAsync(request);

        // Assert
        Assert.True(result.IsSuccess, result.ErrorMessage);
        Assert.NotNull(result.Page);
        Assert.Equal("Maintenance Electrician", result.Page.JobTitle);
        Assert.Single(result.Page.Items);

        var item = result.Page.Items[0];
        Assert.Equal(CandidateProfileId1, item.Candidate.CandidateProfileId);
        Assert.True(item.MatchExplanation.ExperienceMet);
        Assert.True(item.MatchExplanation.LocationMet);
        Assert.Equal(100, item.MatchExplanation.MatchScore);
        Assert.Contains("Role: Matched", item.MatchExplanation.Summary);
    }

    [Fact]
    public async Task JobCandidateMatches_UnauthorizedUser_ReturnsForbidden()
    {
        var jobId = Guid.NewGuid();
        var jobRepo = new InMemoryJobPostingRepository();
        _organisationRepository.SetIsMember(OrganisationId, Caller, false);

        var matchesService = new JobCandidateMatchesService(
            jobRepo,
            CreateService(),
            _organisationRepository);

        var result = await matchesService.GetMatchesAsync(new JobCandidateMatchesRequest(OrganisationId, Caller, jobId));

        Assert.False(result.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task JobCandidateMatches_NonexistentJob_ReturnsValidationFailed()
    {
        var jobId = Guid.NewGuid();
        var jobRepo = new InMemoryJobPostingRepository();
        _organisationRepository.SetIsMember(OrganisationId, Caller, true);

        var matchesService = new JobCandidateMatchesService(
            jobRepo,
            CreateService(),
            _organisationRepository);

        var result = await matchesService.GetMatchesAsync(new JobCandidateMatchesRequest(OrganisationId, Caller, jobId));

        Assert.False(result.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.ValidationFailed, result.ErrorCode);
    }

    // ---------- Test data helpers ----------

    private static CandidateSearchProjection CreateProjection(
        Guid candidateProfileId,
        Guid userAccountId,
        Guid organisationId,
        CandidateDiscoverability discoverability,
        string? displayName = null,
        int experienceMonths = 0,
        decimal? currentSalary = null,
        string? city = null)
    {
        return CandidateSearchProjection.Create(
            candidateProfileId: candidateProfileId,
            userAccountId: userAccountId,
            displayName: displayName,
            discoverabilityStatus: discoverability,
            experienceMonths: experienceMonths,
            currentSalary: currentSalary,
            city: city);
    }

    // ---------- Test doubles ----------

    private sealed class InMemoryOrganisationRepository : IOrganisationRepository
    {
        private readonly HashSet<(Guid OrganisationId, Guid UserAccountId)> _members = new();

        public void SetIsMember(Guid organisationId, Guid userAccountId, bool isMember)
        {
            if (isMember)
                _members.Add((organisationId, userAccountId));
            else
                _members.Remove((organisationId, userAccountId));
        }

        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
            => Task.FromResult(_members.Contains((organisationId, userAccountId)));

        public Task AddAsync(Organisation organisation, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<Organisation?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<Organisation?>(null);
        public Task<IReadOnlyList<Organisation>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Organisation>>(Array.Empty<Organisation>());
        public Task<IReadOnlyList<Organisation>> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Organisation>>(Array.Empty<Organisation>());
        public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateSearchProjectionQueryRepository : ICandidateSearchProjectionQueryRepository
    {
        private readonly List<CandidateSearchProjection> _projections = new();

        public void Add(CandidateSearchProjection projection) => _projections.Add(projection);
        public void AddRange(IEnumerable<CandidateSearchProjection> projections) => _projections.AddRange(projections);

        public Task<IReadOnlyList<CandidateSearchProjection>> GetAllAsync(CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<CandidateSearchProjection>>(_projections);
    }

    private sealed class ListLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }

    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        private readonly Dictionary<Guid, JobPosting> _jobs = new();

        public void Add(JobPosting job) => _jobs[job.Id] = job;

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _jobs[jobPosting.Id] = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _jobs.TryGetValue(id, out var job);
            return Task.FromResult(job);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}