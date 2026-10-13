using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E07;

public class ImplementTests
{
    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        private readonly Dictionary<Guid, JobPosting> _store = new();

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _store[jobPosting.Id] = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _store.TryGetValue(id, out var posting);
            return Task.FromResult(posting);
        }

        public Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
        {
            var list = _store.Values
                .Where(p => p.Status == DraftStatus.Published && (sinceUtc == null || p.UpdatedAt >= sinceUtc.Value))
                .Take(limit)
                .ToList();
            return Task.FromResult<IReadOnlyList<JobPosting>>(list);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobSearchProjectionRepository : IJobSearchProjectionRepository
    {
        private readonly Dictionary<Guid, JobSearchProjection> _store = new();

        public Task<JobSearchProjection?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            var match = _store.Values.FirstOrDefault(x => x.JobPostingId == jobPostingId);
            return Task.FromResult(match);
        }

        public Task<JobSearchProjection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _store.TryGetValue(id, out var match);
            return Task.FromResult(match);
        }

        public Task UpsertAsync(JobSearchProjection projection, CancellationToken cancellationToken = default)
        {
            _store[projection.Id] = projection;
            return Task.CompletedTask;
        }

        public Task DeleteByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            var keysToRemove = _store.Where(kvp => kvp.Value.JobPostingId == jobPostingId).Select(kvp => kvp.Key).ToList();
            foreach (var key in keysToRemove)
            {
                _store.Remove(key);
            }
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<JobSearchProjection>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyList<JobSearchProjection> list = _store.Values.ToList();
            return Task.FromResult(list);
        }

        public Task TruncateAllAsync(CancellationToken cancellationToken = default)
        {
            _store.Clear();
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task ProjectJobAsync_PublishedJob_BuildsProjectionAndFacetBridgesWithoutSecrets()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var service = new JobSearchProjectorService(jobRepo, projRepo, logger);

        var orgId = Guid.NewGuid();
        var jobPosting = JobPosting.Create(
            organisationId: orgId,
            title: "Fleet Driver",
            description: "Drive commercial light vehicles across designated delivery hubs.",
            engagementMode: EngagementMode.Contract,
            vacancyCount: 5,
            urgency: Urgency.Urgent
        );
        jobPosting.Submit();
        jobPosting.Publish();

        // Act
        var result = await service.ProjectJobAsync(
            jobPosting: jobPosting,
            organisationName: "Swift Logistics India",
            isOrgVerified: true,
            directEmployer: true,
            minSalary: 22000m,
            maxSalary: 30000m,
            payFrequency: PayFrequency.Monthly
        );

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Projection);
        Assert.Equal("Fleet Driver", result.Projection.Title);
        Assert.Equal("Swift Logistics India", result.Projection.OrganisationName);
        Assert.Equal(22000m, result.Projection.MinSalary);
        Assert.Equal(30000m, result.Projection.MaxSalary);
        Assert.True(result.Projection.IsOrganisationVerified);
        Assert.True(result.Projection.DirectEmployer);

        // Verify stored projection
        var stored = await projRepo.GetByJobPostingIdAsync(jobPosting.Id);
        Assert.NotNull(stored);
        Assert.Equal(jobPosting.Id, stored.JobPostingId);
        Assert.Equal(DraftStatus.Published, stored.Status);

        // Verify no sensitive fields in projection
        var props = typeof(JobSearchReadModel).GetProperties().Select(p => p.Name).ToList();
        var forbidden = new[] { "Password", "Secret", "Token", "RecruiterPhone", "RecruiterEmail" };
        foreach (var f in forbidden)
        {
            Assert.DoesNotContain(props, p => p.Equals(f, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public async Task ProjectJobAsync_UnpublishedJob_RemovesExistingProjection()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var service = new JobSearchProjectorService(jobRepo, projRepo, logger);

        var orgId = Guid.NewGuid();
        var jobPosting = JobPosting.Create(
            organisationId: orgId,
            title: "Warehouse Helper",
            description: "Helper duties.",
            engagementMode: EngagementMode.FullTime
        );

        // Seed an existing projection
        var existing = JobSearchProjection.Create(
            jobPostingId: jobPosting.Id,
            organisationId: orgId,
            organisationName: "Store Corp",
            title: "Warehouse Helper",
            engagementMode: EngagementMode.FullTime,
            workMode: WorkMode.Onsite
        );
        await projRepo.UpsertAsync(existing);

        // Act
        var result = await service.ProjectJobAsync(jobPosting, "Store Corp");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Projection);

        var stored = await projRepo.GetByJobPostingIdAsync(jobPosting.Id);
        Assert.Null(stored); // Projection must be removed
    }

    [Fact]
    public async Task RebuildAllAsync_IteratesCanonicalPostingsAndReturnsAccurateCount()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var service = new JobSearchProjectorService(jobRepo, projRepo, logger);

        var orgId = Guid.NewGuid();
        var postings = new List<JobPosting>();
        for (int i = 0; i < 3; i++)
        {
            var p = JobPosting.Create(
                organisationId: orgId,
                title: $"Retail Associate {i}",
                description: $"Retail customer support role {i}",
                engagementMode: EngagementMode.PartTime
            );
            p.Submit();
            p.Publish();
            postings.Add(p);
        }

        // Act
        var result = await service.RebuildAllAsync(postings, _ => "Retail India Pvt Ltd");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.RebuiltCount);

        var allProjections = await projRepo.GetAllAsync();
        Assert.Equal(3, allProjections.Count);
    }

    [Fact]
    public async Task ProjectJobByIdAsync_WhenPostingDoesNotExist_ReturnsJobPostingNotFound()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var service = new JobSearchProjectorService(jobRepo, projRepo, logger);

        // Act
        var result = await service.ProjectJobByIdAsync(Guid.NewGuid(), "Sample Org");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchProjectorErrorCodes.JobPostingNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task RebuildJobSearchProjectionsHandler_TruncatesAndRebuilds_Successfully()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var serviceLogger = NullLogger<JobSearchProjectorService>.Instance;
        var handlerLogger = NullLogger<RebuildJobSearchProjectionsHandler>.Instance;
        var projectorService = new JobSearchProjectorService(jobRepo, projRepo, serviceLogger);
        var handler = new RebuildJobSearchProjectionsHandler(jobRepo, projRepo, projectorService, handlerLogger);

        var orgId = Guid.NewGuid();
        for (int i = 0; i < 4; i++)
        {
            var p = JobPosting.Create(
                organisationId: orgId,
                title: $"Driver Role {i}",
                description: $"Driver details {i}",
                engagementMode: EngagementMode.Contract
            );
            p.Submit();
            p.Publish();
            await jobRepo.AddAsync(p);
        }

        var command = new RebuildJobSearchProjectionsCommand(
            WatermarkSinceUtc: null,
            TruncateBeforeRebuild: true,
            BatchSize: 100);

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(4, result.TotalProcessed);
        Assert.Equal(4, result.TotalProjected);

        var projections = await projRepo.GetAllAsync();
        Assert.Equal(4, projections.Count);
    }

    [Fact]
    public void JobSearchInputParser_ValidFilters_TranslatesToNormalizedCriteria()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        var roleId = Guid.NewGuid();
        var specId = Guid.NewGuid();
        var input = new JobSearchInput(
            Query: "  Fleet Driver  ",
            RoleIds: new[] { roleId },
            SpecialisationIds: new[] { specId },
            Salary: new SalaryFilterInput(MonthlyMin: 20000m, MonthlyMax: 35000m),
            Experience: new ExperienceFilterInput(MinMonths: 6, MaxMonths: 24),
            WorkModes: new[] { WorkMode.Onsite },
            EngagementTypes: new[] { EngagementMode.FullTime },
            HiringUrgency: new[] { Urgency.Urgent },
            PostedWithin: SearchDatePosted.Last7Days,
            VerifiedEmployerOnly: true,
            DirectEmployerOnly: true,
            Sort: JobSort.SalaryHighToLow,
            First: 25
        );

        // Act
        var result = parser.Parse(input);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Criteria);
        Assert.Equal("Fleet Driver", result.Criteria.Query);
        Assert.Equal(new[] { roleId }, result.Criteria.RoleIds);
        Assert.Equal(new[] { specId }, result.Criteria.SpecialisationIds);
        Assert.Equal(20000m, result.Criteria.MonthlyMinSalary);
        Assert.Equal(35000m, result.Criteria.MonthlyMaxSalary);
        Assert.Equal(6, result.Criteria.MinExperienceMonths);
        Assert.Equal(24, result.Criteria.MaxExperienceMonths);
        Assert.Equal(JobSort.SalaryHighToLow, result.Criteria.Sort);
        Assert.Equal(25, result.Criteria.PageSize);
        Assert.True(result.Criteria.VerifiedEmployerOnly);
        Assert.True(result.Criteria.DirectEmployerOnly);
        Assert.NotNull(result.Criteria.PostedAfterUtc);
    }

    [Fact]
    public void JobSearchInputParser_ContradictorySalary_RejectsWithInvalidFilter()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        var input = new JobSearchInput(
            Salary: new SalaryFilterInput(MonthlyMin: 50000m, MonthlyMax: 20000m)
        );

        // Act
        var result = parser.Parse(input);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidFilter, result.ErrorCode);
    }

    [Fact]
    public void JobSearchInputParser_NegativeExperience_RejectsWithInvalidFilter()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        var input = new JobSearchInput(
            Experience: new ExperienceFilterInput(MinMonths: -5)
        );

        // Act
        var result = parser.Parse(input);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidFilter, result.ErrorCode);
    }

    [Fact]
    public void JobSearchInputParser_DistanceSortWithoutCoordinates_RejectsWithInvalidFilter()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        var input = new JobSearchInput(
            Sort: JobSort.Distance
        );

        // Act
        var result = parser.Parse(input);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidFilter, result.ErrorCode);
    }

    [Fact]
    public void JobSearchInputParser_MalformedCursor_RejectsWithInvalidCursor()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        var input = new JobSearchInput(
            After: "this-is-not-valid-base64-or-cursor"
        );

        // Act
        var result = parser.Parse(input);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidCursor, result.ErrorCode);
    }

    [Fact]
    public void JobSearchQueryEngine_EqualSortRows_CursorPagination_NoDuplicatesOrOmissions()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        var fixedDate = new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc);

        var projections = new List<JobSearchProjection>();
        for (int i = 0; i < 5; i++)
        {
            var p = JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Global Logistics",
                title: $"Courier Delivery {i}",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                postedAt: fixedDate // All rows have equal postedAt timestamp!
            );
            projections.Add(p);
        }

        // Act: Page 1 with First = 2
        var input1 = new JobSearchInput(First: 2, Sort: JobSort.Newest);
        var parseRes1 = parser.Parse(input1);
        Assert.True(parseRes1.IsSuccess);

        var res1 = JobSearchQueryEngine.Execute(
            projections,
            parseRes1.Criteria!.ToDomainFilter(),
            first: parseRes1.Criteria.PageSize,
            after: input1.After,
            sort: parseRes1.Criteria.ToDomainSort());

        Assert.True(res1.IsSuccess);
        var page1 = res1.Value!;

        // Assert Page 1
        Assert.Equal(2, page1.Items.Count);
        Assert.True(page1.PageInfo.HasNextPage);
        Assert.NotNull(page1.PageInfo.EndCursor);

        // Act: Page 2 using EndCursor from Page 1
        var input2 = new JobSearchInput(First: 2, After: page1.PageInfo.EndCursor, Sort: JobSort.Newest);
        var parseRes2 = parser.Parse(input2);
        Assert.True(parseRes2.IsSuccess);

        var res2 = JobSearchQueryEngine.Execute(
            projections,
            parseRes2.Criteria!.ToDomainFilter(),
            first: parseRes2.Criteria.PageSize,
            after: input2.After,
            sort: parseRes2.Criteria.ToDomainSort());

        Assert.True(res2.IsSuccess);
        var page2 = res2.Value!;

        // Assert Page 2
        Assert.Equal(2, page2.Items.Count);
        Assert.True(page2.PageInfo.HasNextPage);
        Assert.NotNull(page2.PageInfo.EndCursor);

        // Act: Page 3 using EndCursor from Page 2
        var input3 = new JobSearchInput(First: 2, After: page2.PageInfo.EndCursor, Sort: JobSort.Newest);
        var parseRes3 = parser.Parse(input3);
        Assert.True(parseRes3.IsSuccess);

        var res3 = JobSearchQueryEngine.Execute(
            projections,
            parseRes3.Criteria!.ToDomainFilter(),
            first: parseRes3.Criteria.PageSize,
            after: input3.After,
            sort: parseRes3.Criteria.ToDomainSort());

        Assert.True(res3.IsSuccess);
        var page3 = res3.Value!;

        // Assert Page 3
        Assert.Single(page3.Items);
        Assert.False(page3.PageInfo.HasNextPage);

        // Verify: No duplicates across pages and union contains all 5 items
        var allIds = page1.Items.Concat(page2.Items).Concat(page3.Items)
            .Select(e => e.Id).ToList();

        Assert.Equal(5, allIds.Count);
        Assert.Equal(5, allIds.Distinct().Count()); // Unique tie-breaker guarantees NO duplicates
    }

    [Fact]
    public void JobSearchQueryEngine_ValidFilterWithNoMatches_ReturnsEmptyConnectionWithValidPageInfo()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        var projections = new List<JobSearchProjection>
        {
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Tech Hub",
                title: "Software Engineer",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Remote
            )
        };

        // Query for non-existent title
        var input = new JobSearchInput(Query: "Civil Engineer");
        var parseRes = parser.Parse(input);
        Assert.True(parseRes.IsSuccess);

        // Act
        var result = JobSearchQueryEngine.Execute(
            projections,
            parseRes.Criteria!.ToDomainFilter(),
            first: parseRes.Criteria.PageSize,
            after: input.After,
            sort: parseRes.Criteria.ToDomainSort());

        // Assert
        Assert.True(result.IsSuccess);
        var page = result.Value!;
        Assert.Empty(page.Items);
        Assert.NotNull(page.PageInfo);
        Assert.False(page.PageInfo.HasNextPage);
        Assert.False(page.PageInfo.HasPreviousPage);
        Assert.Null(page.PageInfo.StartCursor);
        Assert.Null(page.PageInfo.EndCursor);
        Assert.Equal(0, page.TotalCount);
    }
}

