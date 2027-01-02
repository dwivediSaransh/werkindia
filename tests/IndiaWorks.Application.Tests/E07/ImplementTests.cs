using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
// Import the implement namespace
using IndiaWorks.Application.Features.E07.Implement;
// Alias to disambiguate JobSearchQueryEngine from domain version
using JobSearchQueryEngineImpl = IndiaWorks.Application.Features.E07.Implement.JobSearchQueryEngine;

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
            compensation: CompensationPackage.Create(jobPosting.Id, CurrencyCode.INR, PayFrequency.Monthly,
                grossMinAmount: 22000m, grossMaxAmount: 30000m)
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

        var res1 = JobSearchQueryEngineImpl.Execute(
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

        var res2 = JobSearchQueryEngineImpl.Execute(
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

        var res3 = JobSearchQueryEngineImpl.Execute(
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
    public void JobSearchQueryEngine_GeoRadiusFilter_ReturnsJobsWithinRadius()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        // Create test data: one job at the center, one nearby, one far away
        var centerLat = 12.9716m; // Bangalore latitude
        var centerLng = 77.5946m; // Bangalore longitude
        
        var projections = new List<JobSearchProjection>
        {
            // Job at exact center (0 km distance)
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Center Company",
                title: "Center Job",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                latitude: centerLat,
                longitude: centerLng
            ),
            // Job approximately 10km away
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Near Company",
                title: "Near Job",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                latitude: 12.9716m + 0.09m, // Approximately 10km north
                longitude: 77.5946m
            ),
            // Job approximately 50km away (outside 20km radius)
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Far Company",
                title: "Far Job",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                latitude: 12.9716m + 0.45m, // Approximately 50km north
                longitude: 77.5946m
            )
        };

        // Act: Search with 20km radius around Bangalore
        var input = new JobSearchInput(
            Location: new JobLocationFilterInput(
                Latitude: centerLat,
                Longitude: centerLng,
                RadiusKm: 20m)
        );
        var parseRes = parser.Parse(input);
        Assert.True(parseRes.IsSuccess);

        var result = JobSearchQueryEngineImpl.Execute(
            projections,
            parseRes.Criteria!.ToDomainFilter(),
            first: 10,
            after: input.After,
            sort: parseRes.Criteria.ToDomainSort());

        // Assert
        Assert.True(result.IsSuccess);
        var page = result.Value!;
        Assert.Equal(2, page.Items.Count); // Should find center and near jobs
        
        // Verify jobs are sorted by distance (closest first)
        Assert.Equal("Center Job", page.Items[0].Title);
        Assert.Equal("Near Job", page.Items[1].Title);
        
        // Verify far job is not included
        Assert.DoesNotContain(page.Items, item => item.Title == "Far Job");
    }

    [Fact]
    public void JobSearchQueryEngine_GeoRadiusFilter_ZeroRadius_ReturnsOnlyExactMatches()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        var lat = 12.9716m;
        var lng = 77.5946m;
        
        var projections = new List<JobSearchProjection>
        {
            // Job at exact center
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Exact Match Co",
                title: "Exact Match Job",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                latitude: lat,
                longitude: lng
            ),
            // Job very close but not exact (should be excluded with 0 radius)
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Near Match Co",
                title: "Near Match Job",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                latitude: lat + 0.0001m, // Very small offset
                longitude: lng
            )
        };

        // Act: Search with 0km radius
        var input = new JobSearchInput(
            Location: new JobLocationFilterInput(
                Latitude: lat,
                Longitude: lng,
                RadiusKm: 0m)
        );
        var parseRes = parser.Parse(input);
        Assert.True(parseRes.IsSuccess);

        var result = JobSearchQueryEngineImpl.Execute(
            projections,
            parseRes.Criteria!.ToDomainFilter(),
            first: 10,
            after: input.After,
            sort: parseRes.Criteria.ToDomainSort());

        // Assert
        Assert.True(result.IsSuccess);
        var page = result.Value!;
        Assert.Single(page.Items); // Should find only the exact match
        Assert.Equal("Exact Match Job", page.Items[0].Title);
    }

    [Fact]
    public void JobSearchQueryEngine_GeoRadiusFilter_LargeRadius_ReturnsAllJobs()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        var lat = 12.9716m;
        var lng = 77.5946m;
        
        var projections = new List<JobSearchProjection>
        {
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Job 1",
                title: "Title 1",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                latitude: lat,
                longitude: lng
            ),
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Job 2",
                title: "Title 2",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                latitude: lat + 1.0m, // ~111km away
                longitude: lng
            )
        };

        // Act: Search with very large radius (1000km)
        var input = new JobSearchInput(
            Location: new JobLocationFilterInput(
                Latitude: lat,
                Longitude: lng,
                RadiusKm: 1000m)
        );
        var parseRes = parser.Parse(input);
        Assert.True(parseRes.IsSuccess);

        var result = JobSearchQueryEngineImpl.Execute(
            projections,
            parseRes.Criteria!.ToDomainFilter(),
            first: 10,
            after: input.After,
            sort: parseRes.Criteria.ToDomainSort());

        // Assert
        Assert.True(result.IsSuccess);
        var page = result.Value!;
        Assert.Equal(2, page.Items.Count); // Should find both jobs
    }

    [Theory]
    [InlineData(13, 78, -5)]
    [InlineData(13, null, 10)]
    [InlineData(null, 78, 10)]
    [InlineData(null, null, 10)]
    [InlineData(91, 78, 10)]
    [InlineData(13, 181, 10)]
    public void JobSearchInputParser_RejectsInvalidGeoRadiusFilters(int? latitude, int? longitude, int radius)
    {
        var result = new JobSearchInputParser().Parse(new JobSearchInput(
            Location: new JobLocationFilterInput(Latitude: latitude, Longitude: longitude, RadiusKm: radius)));

        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidFilter, result.ErrorCode);
    }

    [Fact]
    public void JobSearchQueryEngine_GeoRadiusFilter_NegativeRadius_ReturnsValidationFailed()
    {
        var filter = new JobSearchFilter(Latitude: 12.9716m, Longitude: 77.5946m, RadiusKm: -5m);
        var result = JobSearchQueryEngineImpl.Execute([], filter, first: 10, after: null, JobSearchSort.Relevance);

        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidFilter, result.ErrorCode);
        Assert.Contains("Radius cannot be negative", result.ErrorMessage!);
    }

    [Theory]
    [InlineData(13, null)]
    [InlineData(null, 78)]
    public void JobSearchQueryEngine_GeoRadiusFilter_MissingLatitudeOrLongitude_ReturnsValidationFailed(
        int? latitude, int? longitude)
    {
        var filter = new JobSearchFilter(Latitude: latitude, Longitude: longitude, RadiusKm: 10m);
        var result = JobSearchQueryEngineImpl.Execute([], filter, first: 10, after: null, JobSearchSort.Relevance);

        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidFilter, result.ErrorCode);
        Assert.Contains("Latitude and Longitude must both be provided", result.ErrorMessage!);
    }

    [Fact]
    public void JobSearchQueryEngine_NearestSort_SortsByDistance()
    {
        // Arrange
        var parser = new JobSearchInputParser();
        var centerLat = 12.9716m;
        var centerLng = 77.5946m;
        
        var projections = new List<JobSearchProjection>
        {
            // Farthest first (to test sorting)
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Far Company",
                title: "Far Job",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                latitude: centerLat + 0.5m, // ~55km away
                longitude: centerLng
            ),
            // Closest
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Close Company",
                title: "Close Job",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                latitude: centerLat + 0.05m, // ~5.5km away
                longitude: centerLng
            ),
            // Middle distance
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Middle Company",
                title: "Middle Job",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                latitude: centerLat + 0.2m, // ~22km away
                longitude: centerLng
            )
        };

        // Act: Search with nearest sort
        var input = new JobSearchInput(
            Location: new JobLocationFilterInput(
                Latitude: centerLat,
                Longitude: centerLng),
            Sort: JobSort.Distance
        );
        var parseRes = parser.Parse(input);
        Assert.True(parseRes.IsSuccess);

        var result = JobSearchQueryEngineImpl.Execute(
            projections,
            parseRes.Criteria!.ToDomainFilter(),
            first: 10,
            after: input.After,
            sort: parseRes.Criteria.ToDomainSort());

        // Assert
        Assert.True(result.IsSuccess);
        var page = result.Value!;
        Assert.Equal(3, page.Items.Count);
        
        // Verify sorted by distance (closest first)
        Assert.Equal("Close Job", page.Items[0].Title);
        Assert.Equal("Middle Job", page.Items[1].Title);
        Assert.Equal("Far Job", page.Items[2].Title);
    }

    [Fact]
    public void JobSearchQueryEngine_NearestSort_WithoutCoordinates_FallsBackToRelevance()
    {
        System.Console.WriteLine("*** TEST START: JobSearchQueryEngine_NearestSort_WithoutCoordinates_FallsBackToRelevance ***");
        // Arrange
        var parser = new JobSearchInputParser();
        var projections = new List<JobSearchProjection>
        {
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Company A",
                title: "Job A",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                urgency: Urgency.Urgent,
                postedAt: new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc)
            ),
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Company B",
                title: "Job B",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                urgency: Urgency.Normal,
                postedAt: new DateTime(2026, 10, 2, 10, 0, 0, DateTimeKind.Utc)
            )
        };

        // Act: Search with nearest sort but no coordinates
        var input = new JobSearchInput(
            Sort: JobSort.Nearest
        );
        System.Console.WriteLine($"DEBUG: Test input.Sort = {input.Sort}");
        var parseRes = parser.Parse(input);
        Assert.True(parseRes.IsSuccess);

        var result = JobSearchQueryEngineImpl.Execute(
            projections,
            parseRes.Criteria!.ToDomainFilter(),
            first: 10,
            after: input.After,
            sort: parseRes.Criteria.ToDomainSort());
        
        // Assert
        Assert.True(result.IsSuccess);
        var page = result.Value!;
        Assert.Equal(2, page.Items.Count);

        // Should fall back to relevance sort (urgency descending, then postedAt descending)
        // Job A has Urgent urgency, Job B has Normal urgency, so Job A should come first
        Assert.Equal("Job A", page.Items[0].Title);
        Assert.Equal("Job B", page.Items[1].Title);
    }

    [Fact]
    public async Task JobSearchService_SkillsFilter_ReturnsMatchingProjections()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var projectorService = new JobSearchProjectorService(jobRepo, projRepo, logger);
        var searchService = new JobSearchService(projRepo);

        var orgId = Guid.NewGuid();
        long skillId1Long = 1;
        byte[] skillId1Bytes = new byte[16];
        BitConverter.GetBytes(skillId1Long).CopyTo(skillId1Bytes, 0);
        var skillId1 = new Guid(skillId1Bytes);
        long skillId2Long = 2;
        byte[] skillId2Bytes = new byte[16];
        BitConverter.GetBytes(skillId2Long).CopyTo(skillId2Bytes, 0);
        var skillId2 = new Guid(skillId2Bytes);

        // Job with skill 1
        var job1 = JobPosting.Create(
            organisationId: orgId,
            title: "Java Developer",
            description: "Develop Java applications",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 2
        );
        job1.Submit();
        job1.Publish();
        job1.AddSkillRequirement(skillId1, "Java", RequirementLevel.Required);

        // Job with skill 2
        var job2 = JobPosting.Create(
            organisationId: orgId,
            title: "Python Developer",
            description: "Develop Python applications",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 1
        );
        job2.Submit();
        job2.Publish();
        job2.AddSkillRequirement(skillId2, "Python", RequirementLevel.Required);

        // Job with both skills
        var job3 = JobPosting.Create(
            organisationId: orgId,
            title: "Full Stack Developer",
            description: "Develop full stack applications",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 3
        );
        job3.Submit();
        job3.Publish();
        job3.AddSkillRequirement(skillId1, "Java", RequirementLevel.Required);
        job3.AddSkillRequirement(skillId2, "Python", RequirementLevel.Preferred);

        await jobRepo.AddAsync(job1);
        await jobRepo.AddAsync(job2);
        await jobRepo.AddAsync(job3);

        // Project jobs to create search projections
        await projectorService.ProjectJobAsync(job1, "Tech Corp", true, true);
        await projectorService.ProjectJobAsync(job2, "Tech Corp", true, true);
        await projectorService.ProjectJobAsync(job3, "Tech Corp", true, true);

        // Act: Search for jobs with skill 1 (Java)
        var criteria = new JobSearchCriteria(
            Query: null,
            JobFamilyIds: null,
            RoleIds: null,
            SpecialisationIds: null,
            OrganisationIndustryCodes: null,
            EmployerSectors: null,
            EducationLevelCodes: null,
            MinExperienceMonths: null,
            MaxExperienceMonths: null,
            EngagementModes: null,
            WorkModes: null,
            HiringUrgencies: null,
            GeographyIds: null,
            Latitude: null,
            Longitude: null,
            RadiusKm: null,
            MonthlyMinSalary: null,
            MonthlyMaxSalary: null,
            PostedAfterUtc: null,
            EmployeeBands: null,
            SourceTypes: null,
            VerifiedEmployerOnly: false,
            DirectEmployerOnly: false,
            FresherFriendly: null,
            HasImmediateCall: null,
            HasWhatsAppContact: null,
            SkillIds: new List<Guid> { skillId1 },
            LanguageIds: null,
            LanguageCodes: null,
            CredentialTypeIds: null,
            AssetTypeIds: null,
            BenefitTypeIds: null,
            BenefitCodes: null,
            ShiftTypes: null,
            Sort: JobSort.Relevance,
            Cursor: null,
            PageSize: 10
        );

        var result = await searchService.SearchAsync(criteria);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count); // job1 and job3 should match
        Assert.Contains(result, p => p.Title == "Java Developer");
        Assert.Contains(result, p => p.Title == "Full Stack Developer");
        Assert.DoesNotContain(result, p => p.Title == "Python Developer");
    }

    [Fact]
    public async Task JobSearchService_LanguagesFilter_ReturnsMatchingProjections()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var projectorService = new JobSearchProjectorService(jobRepo, projRepo, logger);
        var searchService = new JobSearchService(projRepo);

        var orgId = Guid.NewGuid();

        // Job requiring English
        var job1 = JobPosting.Create(
            organisationId: orgId,
            title: "Customer Support",
            description: "Support customers in English",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 5
        );
        job1.Submit();
        job1.Publish();
        job1.AddLanguageRequirement("EN", "English", "Fluent", RequirementLevel.Required);

        // Job requiring Hindi
        var job2 = JobPosting.Create(
            organisationId: orgId,
            title: "Customer Support Hindi",
            description: "Support customers in Hindi",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 3
        );
        job2.Submit();
        job2.Publish();
        job2.AddLanguageRequirement("HI", "Hindi", "Fluent", RequirementLevel.Required);

        // Job requiring both
        var job3 = JobPosting.Create(
            organisationId: orgId,
            title: "Bilingual Support",
            description: "Support customers in English and Hindi",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 4
        );
        job3.Submit();
        job3.Publish();
        job3.AddLanguageRequirement("EN", "English", "Fluent", RequirementLevel.Required);
        job3.AddLanguageRequirement("HI", "Hindi", "Fluent", RequirementLevel.Preferred);

        await jobRepo.AddAsync(job1);
        await jobRepo.AddAsync(job2);
        await jobRepo.AddAsync(job3);

        // Project jobs
        await projectorService.ProjectJobAsync(job1, "Support Inc", true, true);
        await projectorService.ProjectJobAsync(job2, "Support Inc", true, true);
        await projectorService.ProjectJobAsync(job3, "Support Inc", true, true);

        // Act: Search for jobs requiring English
        var criteria = new JobSearchCriteria(
            Query: null,
            JobFamilyIds: null,
            RoleIds: null,
            SpecialisationIds: null,
            OrganisationIndustryCodes: null,
            EmployerSectors: null,
            EducationLevelCodes: null,
            MinExperienceMonths: null,
            MaxExperienceMonths: null,
            EngagementModes: null,
            WorkModes: null,
            HiringUrgencies: null,
            GeographyIds: null,
            Latitude: null,
            Longitude: null,
            RadiusKm: null,
            MonthlyMinSalary: null,
            MonthlyMaxSalary: null,
            PostedAfterUtc: null,
            EmployeeBands: null,
            SourceTypes: null,
            VerifiedEmployerOnly: false,
            DirectEmployerOnly: false,
            FresherFriendly: null,
            HasImmediateCall: null,
            HasWhatsAppContact: null,
            SkillIds: null,
            LanguageIds: null,
            LanguageCodes: new List<string> { "EN" },
            CredentialTypeIds: null,
            AssetTypeIds: null,
            BenefitTypeIds: null,
            BenefitCodes: null,
            ShiftTypes: null,
            Sort: JobSort.Relevance,
            Cursor: null,
            PageSize: 10
        );

        var result = await searchService.SearchAsync(criteria);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count); // job1 and job3 should match
        Assert.Contains(result, p => p.Title == "Customer Support");
        Assert.Contains(result, p => p.Title == "Bilingual Support");
        Assert.DoesNotContain(result, p => p.Title == "Customer Support Hindi");
    }

    [Fact]
    public async Task JobSearchService_CredentialsFilter_ReturnsMatchingProjections()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var projectorService = new JobSearchProjectorService(jobRepo, projRepo, logger);
        var searchService = new JobSearchService(projRepo);

        var orgId = Guid.NewGuid();
        long certId1Long = 1;
        byte[] certId1Bytes = new byte[16];
        BitConverter.GetBytes(certId1Long).CopyTo(certId1Bytes, 0);
        var certId1 = new Guid(certId1Bytes);
        long certId2Long = 2;
        byte[] certId2Bytes = new byte[16];
        BitConverter.GetBytes(certId2Long).CopyTo(certId2Bytes, 0);
        var certId2 = new Guid(certId2Bytes);

        // Job requiring AWS certification
        var job1 = JobPosting.Create(
            organisationId: orgId,
            title: "Cloud Engineer",
            description: "Work with AWS cloud services",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 2
        );
        job1.Submit();
        job1.Publish();
        job1.AddCredentialRequirement(certId1, "AWS Certified Solutions Architect", RequirementLevel.Required);

        // Job requiring Azure certification
        var job2 = JobPosting.Create(
            organisationId: orgId,
            title: "Azure Administrator",
            description: "Manage Azure cloud infrastructure",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 1
        );
        job2.Submit();
        job2.Publish();
        job2.AddCredentialRequirement(certId2, "Microsoft Certified: Azure Administrator", RequirementLevel.Required);

        // Job requiring both
        var job3 = JobPosting.Create(
            organisationId: orgId,
            title: "Cloud Architect",
            description: "Design multi-cloud solutions",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 3
        );
        job3.Submit();
        job3.Publish();
        job3.AddCredentialRequirement(certId1, "AWS Certified Solutions Architect", RequirementLevel.Required);
        job3.AddCredentialRequirement(certId2, "Microsoft Certified: Azure Administrator", RequirementLevel.Preferred);

        await jobRepo.AddAsync(job1);
        await jobRepo.AddAsync(job2);
        await jobRepo.AddAsync(job3);

        // Project jobs
        await projectorService.ProjectJobAsync(job1, "Cloud Corp", true, true);
        await projectorService.ProjectJobAsync(job2, "Cloud Corp", true, true);
        await projectorService.ProjectJobAsync(job3, "Cloud Corp", true, true);

        // Act: Search for jobs requiring AWS certification
        var criteria = new JobSearchCriteria(
            Query: null,
            JobFamilyIds: null,
            RoleIds: null,
            SpecialisationIds: null,
            OrganisationIndustryCodes: null,
            EmployerSectors: null,
            EducationLevelCodes: null,
            MinExperienceMonths: null,
            MaxExperienceMonths: null,
            EngagementModes: null,
            WorkModes: null,
            HiringUrgencies: null,
            GeographyIds: null,
            Latitude: null,
            Longitude: null,
            RadiusKm: null,
            MonthlyMinSalary: null,
            MonthlyMaxSalary: null,
            PostedAfterUtc: null,
            EmployeeBands: null,
            SourceTypes: null,
            VerifiedEmployerOnly: false,
            DirectEmployerOnly: false,
            FresherFriendly: null,
            HasImmediateCall: null,
            HasWhatsAppContact: null,
            SkillIds: null,
            LanguageIds: null,
            LanguageCodes: null,
            CredentialTypeIds: new List<Guid> { certId1 },
            AssetTypeIds: null,
            BenefitTypeIds: null,
            BenefitCodes: null,
            ShiftTypes: null,
            Sort: JobSort.Relevance,
            Cursor: null,
            PageSize: 10
        );

        var result = await searchService.SearchAsync(criteria);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count); // job1 and job3 should match
        Assert.Contains(result, p => p.Title == "Cloud Engineer");
        Assert.Contains(result, p => p.Title == "Cloud Architect");
        Assert.DoesNotContain(result, p => p.Title == "Azure Administrator");
    }

    [Fact]
    public async Task JobSearchService_AssetsFilter_ReturnsMatchingProjections()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var projectorService = new JobSearchProjectorService(jobRepo, projRepo, logger);
        var searchService = new JobSearchService(projRepo);

        var orgId = Guid.NewGuid();
        long assetId1Long = 1;
        byte[] assetId1Bytes = new byte[16];
        BitConverter.GetBytes(assetId1Long).CopyTo(assetId1Bytes, 0);
        var assetId1 = new Guid(assetId1Bytes);
        long assetId2Long = 2;
        byte[] assetId2Bytes = new byte[16];
        BitConverter.GetBytes(assetId2Long).CopyTo(assetId2Bytes, 0);
        var assetId2 = new Guid(assetId2Bytes);

        // Job requiring laptop
        var job1 = JobPosting.Create(
            organisationId: orgId,
            title: "Remote Developer",
            description: "Work remotely developing software",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 3
        );
        job1.Submit();
        job1.Publish();
        job1.AddAssetRequirement(assetId1, "Laptop", RequirementLevel.Required);

        // Job requiring vehicle
        var job2 = JobPosting.Create(
            organisationId: orgId,
            title: "Delivery Driver",
            description: "Deliver packages using company vehicle",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 2
        );
        job2.Submit();
        job2.Publish();
        job2.AddAssetRequirement(assetId2, "Vehicle", RequirementLevel.Required);

        // Job requiring both
        var job3 = JobPosting.Create(
            organisationId: orgId,
            title: "Field Technician",
            description: "Visit client sites with laptop and vehicle",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 1
        );
        job3.Submit();
        job3.Publish();
        job3.AddAssetRequirement(assetId1, "Laptop", RequirementLevel.Required);
        job3.AddAssetRequirement(assetId2, "Vehicle", RequirementLevel.Required);

        await jobRepo.AddAsync(job1);
        await jobRepo.AddAsync(job2);
        await jobRepo.AddAsync(job3);

        // Project jobs
        await projectorService.ProjectJobAsync(job1, "Tech Solutions", true, true);
        await projectorService.ProjectJobAsync(job2, "Tech Solutions", true, true);
        await projectorService.ProjectJobAsync(job3, "Tech Solutions", true, true);

        // Act: Search for jobs requiring laptop
        var criteria = new JobSearchCriteria(
            Query: null,
            JobFamilyIds: null,
            RoleIds: null,
            SpecialisationIds: null,
            OrganisationIndustryCodes: null,
            EmployerSectors: null,
            EducationLevelCodes: null,
            MinExperienceMonths: null,
            MaxExperienceMonths: null,
            EngagementModes: null,
            WorkModes: null,
            HiringUrgencies: null,
            GeographyIds: null,
            Latitude: null,
            Longitude: null,
            RadiusKm: null,
            MonthlyMinSalary: null,
            MonthlyMaxSalary: null,
            PostedAfterUtc: null,
            EmployeeBands: null,
            SourceTypes: null,
            VerifiedEmployerOnly: false,
            DirectEmployerOnly: false,
            FresherFriendly: null,
            HasImmediateCall: null,
            HasWhatsAppContact: null,
            SkillIds: null,
            LanguageIds: null,
            LanguageCodes: null,
            CredentialTypeIds: null,
            AssetTypeIds: new List<Guid> { assetId1 },
            BenefitTypeIds: null,
            BenefitCodes: null,
            ShiftTypes: null,
            Sort: JobSort.Relevance,
            Cursor: null,
            PageSize: 10
        );

        var result = await searchService.SearchAsync(criteria);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count); // job1 and job3 should match
        Assert.Contains(result, p => p.Title == "Remote Developer");
        Assert.Contains(result, p => p.Title == "Field Technician");
        Assert.DoesNotContain(result, p => p.Title == "Delivery Driver");
    }

    [Fact]
    public async Task JobSearchService_BenefitsFilter_ReturnsMatchingProjections()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var projectorService = new JobSearchProjectorService(jobRepo, projRepo, logger);
        var searchService = new JobSearchService(projRepo);

        var orgId = Guid.NewGuid();
        var healthInsuranceBenefitTypeId = Guid.NewGuid();
        var mealVouchersBenefitTypeId = Guid.NewGuid();

        // Job offering health insurance
        var job1 = JobPosting.Create(
            organisationId: orgId,
            title: "Software Engineer",
            description: "Develop enterprise software",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 4
        );
        job1.Submit();
        job1.Publish();
        job1.AddBenefit(healthInsuranceBenefitTypeId, "Health Insurance");

        // Job offering meal vouchers
        var job2 = JobPosting.Create(
            organisationId: orgId,
            title: "Office Assistant",
            description: "Administrative support role",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 2
        );
        job2.Submit();
        job2.Publish();
        job2.AddBenefit(mealVouchersBenefitTypeId, "Meal Vouchers");

        // Job offering both
        var job3 = JobPosting.Create(
            organisationId: orgId,
            title: "Senior Developer",
            description: "Lead development team",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 2
        );
        job3.Submit();
        job3.Publish();
        job3.AddBenefit(healthInsuranceBenefitTypeId, "Health Insurance");
        job3.AddBenefit(mealVouchersBenefitTypeId, "Meal Vouchers");

        await jobRepo.AddAsync(job1);
        await jobRepo.AddAsync(job2);
        await jobRepo.AddAsync(job3);

        // Project jobs
        await projectorService.ProjectJobAsync(job1, "Tech Solutions", true, true);
        await projectorService.ProjectJobAsync(job2, "Tech Solutions", true, true);
        await projectorService.ProjectJobAsync(job3, "Tech Solutions", true, true);

        // Act: Search for jobs offering health insurance
        var criteria = new JobSearchCriteria(
            Query: null,
            JobFamilyIds: null,
            RoleIds: null,
            SpecialisationIds: null,
            OrganisationIndustryCodes: null,
            EmployerSectors: null,
            EducationLevelCodes: null,
            MinExperienceMonths: null,
            MaxExperienceMonths: null,
            EngagementModes: null,
            WorkModes: null,
            HiringUrgencies: null,
            GeographyIds: null,
            Latitude: null,
            Longitude: null,
            RadiusKm: null,
            MonthlyMinSalary: null,
            MonthlyMaxSalary: null,
            PostedAfterUtc: null,
            EmployeeBands: null,
            SourceTypes: null,
            VerifiedEmployerOnly: false,
            DirectEmployerOnly: false,
            FresherFriendly: null,
            HasImmediateCall: null,
            HasWhatsAppContact: null,
            SkillIds: null,
            LanguageIds: null,
            LanguageCodes: null,
            CredentialTypeIds: null,
            AssetTypeIds: null,
            BenefitTypeIds: new List<Guid> { healthInsuranceBenefitTypeId },
            BenefitCodes: null,
            ShiftTypes: null,
            Sort: JobSort.Relevance,
            Cursor: null,
            PageSize: 10
        );

        var result = await searchService.SearchAsync(criteria);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count); // job1 and job3 should match
        Assert.Contains(result, p => p.Title == "Software Engineer");
        Assert.Contains(result, p => p.Title == "Senior Developer");
        Assert.DoesNotContain(result, p => p.Title == "Office Assistant");
    }

    [Fact]
    public async Task JobSearchService_MultipleFilters_WorkTogether()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var projectorService = new JobSearchProjectorService(jobRepo, projRepo, logger);
        var searchService = new JobSearchService(projRepo);

        var orgId = Guid.NewGuid();
        var skillId = Guid.NewGuid();
        var langId = Guid.NewGuid(); // Not actually used but kept for consistency
        var certId = Guid.NewGuid();
        var benefitTypeId = Guid.NewGuid();

        // Job matching all criteria
        var job1 = JobPosting.Create(
            organisationId: orgId,
            title: "Senior Java Developer",
            description: "Develop Java applications with Spring",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 2
        );
        job1.Submit();
        job1.Publish();
        job1.AddSkillRequirement(skillId, "Java", RequirementLevel.Required);
        job1.AddLanguageRequirement("EN", "English", "Fluent", RequirementLevel.Required);
        job1.AddCredentialRequirement(certId, "Oracle Certified Java Developer", RequirementLevel.Required);
        job1.AddBenefit(benefitTypeId, "Health Insurance");

        // Job matching only skill and language
        var job2 = JobPosting.Create(
            organisationId: orgId,
            title: "Java Developer",
            description: "Develop Java applications",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 3
        );
        job2.Submit();
        job2.Publish();
        job2.AddSkillRequirement(skillId, "Java", RequirementLevel.Required);
        job2.AddLanguageRequirement("EN", "English", "Fluent", RequirementLevel.Required);
        // No credential or benefit

        // Job matching only skill
        var job3 = JobPosting.Create(
            organisationId: orgId,
            title: "Junior Java Developer",
            description: "Learn Java development",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 1
        );
        job3.Submit();
        job3.Publish();
        job3.AddSkillRequirement(skillId, "Java", RequirementLevel.Required);
        // No language, credential, or benefit

        await jobRepo.AddAsync(job1);
        await jobRepo.AddAsync(job2);
        await jobRepo.AddAsync(job3);

        // Project jobs
        await projectorService.ProjectJobAsync(job1, "Tech Corp", true, true);
        await projectorService.ProjectJobAsync(job2, "Tech Corp", true, true);
        await projectorService.ProjectJobAsync(job3, "Tech Corp", true, true);

        // Act: Search for jobs requiring Java skill, English language, Java certification, and health insurance
        var criteria = new JobSearchCriteria(
            Query: null,
            JobFamilyIds: null,
            RoleIds: null,
            SpecialisationIds: null,
            OrganisationIndustryCodes: null,
            EmployerSectors: null,
            EducationLevelCodes: null,
            MinExperienceMonths: null,
            MaxExperienceMonths: null,
            EngagementModes: null,
            WorkModes: null,
            HiringUrgencies: null,
            GeographyIds: null,
            Latitude: null,
            Longitude: null,
            RadiusKm: null,
            MonthlyMinSalary: null,
            MonthlyMaxSalary: null,
            PostedAfterUtc: null,
            EmployeeBands: null,
            SourceTypes: null,
            VerifiedEmployerOnly: false,
            DirectEmployerOnly: false,
            FresherFriendly: null,
            HasImmediateCall: null,
            HasWhatsAppContact: null,
            SkillIds: new List<Guid> { skillId },
            LanguageIds: null,
            LanguageCodes: new List<string> { "EN" },
            CredentialTypeIds: new List<Guid> { certId },
            AssetTypeIds: null,
            BenefitTypeIds: new List<Guid> { benefitTypeId },
            BenefitCodes: null,
            ShiftTypes: null,
            Sort: JobSort.Relevance,
            Cursor: null,
            PageSize: 10
        );

        var result = await searchService.SearchAsync(criteria);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result); // Only job1 should match all criteria
        Assert.Equal("Senior Java Developer", result[0].Title);
    }

    [Fact]
    public async Task JobSearchService_NoMatches_ReturnsEmptyList()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var projectorService = new JobSearchProjectorService(jobRepo, projRepo, logger);
        var searchService = new JobSearchService(projRepo);

        var orgId = Guid.NewGuid();
        var skillId = Guid.NewGuid();

        // Job with different skill
        var job1 = JobPosting.Create(
            organisationId: orgId,
            title: "Python Developer",
            description: "Develop Python applications",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 2
        );
        job1.Submit();
        job1.Publish();
        job1.AddSkillRequirement(Guid.NewGuid(), "Python", RequirementLevel.Required); // Different skill

        await jobRepo.AddAsync(job1);

        // Project job
        await projectorService.ProjectJobAsync(job1, "Tech Corp", true, true);

        // Act: Search for jobs requiring Java skill (which no job has)
        var criteria = new JobSearchCriteria(
            Query: null,
            JobFamilyIds: null,
            RoleIds: null,
            SpecialisationIds: null,
            OrganisationIndustryCodes: null,
            EmployerSectors: null,
            EducationLevelCodes: null,
            MinExperienceMonths: null,
            MaxExperienceMonths: null,
            EngagementModes: null,
            WorkModes: null,
            HiringUrgencies: null,
            GeographyIds: null,
            Latitude: null,
            Longitude: null,
            RadiusKm: null,
            MonthlyMinSalary: null,
            MonthlyMaxSalary: null,
            PostedAfterUtc: null,
            EmployeeBands: null,
            SourceTypes: null,
            VerifiedEmployerOnly: false,
            DirectEmployerOnly: false,
            FresherFriendly: null,
            HasImmediateCall: null,
            HasWhatsAppContact: null,
            SkillIds: new List<Guid> { skillId }, // Java skill ID
            LanguageIds: null,
            LanguageCodes: null,
            CredentialTypeIds: null,
            AssetTypeIds: null,
            BenefitTypeIds: null,
            BenefitCodes: null,
            ShiftTypes: null,
            Sort: JobSort.Relevance,
            Cursor: null,
            PageSize: 10
        );

        var result = await searchService.SearchAsync(criteria);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result); // Should be empty
    }

    #region IW8-146 CandidateJobEligibilityService Tests

    private sealed class InMemoryCandidateProfileRepository : ICandidateProfileRepository
    {
        private readonly Dictionary<Guid, CandidateProfile> _store = new();
        public void Add(CandidateProfile profile) => _store[profile.Id] = profile;
        public Task<CandidateProfile?> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            _store.TryGetValue(candidateProfileId, out var profile);
            return Task.FromResult(profile);
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateCredentialRepository : ICandidateCredentialRepository
    {
        private readonly List<CandidateCredential> _store = new();
        public void Add(CandidateCredential credential) => _store.Add(credential);
        public Task<IReadOnlyList<CandidateCredential>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CandidateCredential> list = _store.Where(c => c.CandidateProfileId == candidateProfileId).ToList();
            return Task.FromResult(list);
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateEducationRepository : ICandidateEducationRepository
    {
        private readonly List<CandidateEducation> _store = new();
        public void Add(CandidateEducation education) => _store.Add(education);
        public Task<IReadOnlyList<CandidateEducation>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CandidateEducation> list = _store.Where(e => e.CandidateProfileId == candidateProfileId).ToList();
            return Task.FromResult(list);
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateSkillRepository : ICandidateSkillRepository
    {
        private readonly List<CandidateSkill> _store = new();
        public void Add(CandidateSkill skill) => _store.Add(skill);
        public Task<IReadOnlyList<CandidateSkill>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CandidateSkill> list = _store.Where(s => s.CandidateProfileId == candidateProfileId).ToList();
            return Task.FromResult(list);
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateLanguageRepository : ICandidateLanguageRepository
    {
        private readonly List<CandidateLanguage> _store = new();
        public void Add(CandidateLanguage language) => _store.Add(language);
        public Task<IReadOnlyList<CandidateLanguage>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CandidateLanguage> list = _store.Where(l => l.CandidateProfileId == candidateProfileId).ToList();
            return Task.FromResult(list);
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task EvaluateAsync_CandidateNotFound_ReturnsFailResultWithCandidateNotFoundCode()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();
        var jobRepo = new InMemoryJobPostingRepository();

        var service = new CandidateJobEligibilityService(profileRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);

        var result = await service.EvaluateAsync(new CandidateJobEligibilityRequest(Guid.NewGuid(), Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("CANDIDATE_NOT_FOUND", result.ErrorCode);
    }

    [Fact]
    public async Task EvaluateAsync_JobPostingNotFound_ReturnsFailResultWithJobPostingNotFoundCode()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();
        var jobRepo = new InMemoryJobPostingRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Aarav Sharma");
        profileRepo.Add(profile);

        var service = new CandidateJobEligibilityService(profileRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);

        var result = await service.EvaluateAsync(new CandidateJobEligibilityRequest(profile.Id, Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal("JOB_POSTING_NOT_FOUND", result.ErrorCode);
    }

    [Fact]
    public async Task EvaluateAsync_CandidateMissingRequiredCredential_ReturnsHardGateFailureAndIneligible()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();
        var jobRepo = new InMemoryJobPostingRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Priya Patel");
        profileRepo.Add(profile);

        var job = JobPosting.Create(Guid.NewGuid(), "Forklift Operator", "Warehouse forklift driving", EngagementMode.FullTime, 1);
        job.JobCredentialRequirements.Add(JobCredentialRequirement.Create(job.Id, credentialTypeId: 101, RequirementLevel.Required));
        await jobRepo.AddAsync(job);

        var service = new CandidateJobEligibilityService(profileRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);

        var result = await service.EvaluateAsync(new CandidateJobEligibilityRequest(profile.Id, job.Id));

        Assert.True(result.IsSuccess);
        Assert.False(result.IsEligible);
        Assert.Contains(result.HardGateFailures, f => f.Contains("101"));
    }

    [Fact]
    public async Task EvaluateAsync_CandidateWithExpiredRequiredCredential_ReturnsHardGateFailureAndIneligible()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();
        var jobRepo = new InMemoryJobPostingRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Rohan Gupta");
        profileRepo.Add(profile);

        var expiredCred = CandidateCredential.Create(
            profile.Id,
            credentialTypeId: 202,
            issuer: "RTO",
            issueDate: new DateOnly(2020, 1, 1),
            expiryDate: new DateOnly(2022, 1, 1));
        credRepo.Add(expiredCred);

        var job = JobPosting.Create(Guid.NewGuid(), "Heavy Vehicle Driver", "Commercial driving", EngagementMode.FullTime, 2);
        job.JobCredentialRequirements.Add(JobCredentialRequirement.Create(job.Id, credentialTypeId: 202, RequirementLevel.Required));
        await jobRepo.AddAsync(job);

        var service = new CandidateJobEligibilityService(profileRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);

        var result = await service.EvaluateAsync(new CandidateJobEligibilityRequest(profile.Id, job.Id));

        Assert.True(result.IsSuccess);
        Assert.False(result.IsEligible);
        Assert.Contains(result.HardGateFailures, f => f.Contains("expired") && f.Contains("202"));
    }

    [Fact]
    public async Task EvaluateAsync_CandidateMissingPreferredCredential_ReturnsWarningAndRemainsEligible()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();
        var jobRepo = new InMemoryJobPostingRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Ananya Singh");
        profileRepo.Add(profile);

        var job = JobPosting.Create(Guid.NewGuid(), "Office Assistant", "General office support", EngagementMode.FullTime, 1);
        job.JobCredentialRequirements.Add(JobCredentialRequirement.Create(job.Id, credentialTypeId: 303, RequirementLevel.Preferred));
        await jobRepo.AddAsync(job);

        var service = new CandidateJobEligibilityService(profileRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);

        var result = await service.EvaluateAsync(new CandidateJobEligibilityRequest(profile.Id, job.Id));

        Assert.True(result.IsSuccess);
        Assert.True(result.IsEligible);
        Assert.Empty(result.HardGateFailures);
        Assert.Contains(result.Warnings, w => w.Contains("303"));
    }

    [Fact]
    public async Task EvaluateAsync_CandidateMissingRequiredEducation_ReturnsHardGateFailureAndIneligible()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();
        var jobRepo = new InMemoryJobPostingRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Vikram Mehta");
        profileRepo.Add(profile);

        var job = JobPosting.Create(Guid.NewGuid(), "Accountant", "Manage books", EngagementMode.FullTime, 1);
        job.JobEducationRequirements.Add(JobEducationRequirement.Create(job.Id, educationLevelCode: "GRADUATE", courseCode: "BCOM", level: RequirementLevel.Required));
        await jobRepo.AddAsync(job);

        var service = new CandidateJobEligibilityService(profileRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);

        var result = await service.EvaluateAsync(new CandidateJobEligibilityRequest(profile.Id, job.Id));

        Assert.True(result.IsSuccess);
        Assert.False(result.IsEligible);
        Assert.Contains(result.HardGateFailures, f => f.Contains("GRADUATE"));
    }

    [Fact]
    public async Task EvaluateAsync_CandidateMissingRequiredSkill_ReturnsHardGateFailureAndIneligible()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();
        var jobRepo = new InMemoryJobPostingRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Suresh Joshi");
        profileRepo.Add(profile);

        var job = JobPosting.Create(Guid.NewGuid(), "Electrician", "Wiring and electrical repairs", EngagementMode.FullTime, 1);
        job.JobSkillRequirements.Add(JobSkillRequirement.Create(job.Id, skillId: 501, RequirementLevel.Required));
        await jobRepo.AddAsync(job);

        var service = new CandidateJobEligibilityService(profileRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);

        var result = await service.EvaluateAsync(new CandidateJobEligibilityRequest(profile.Id, job.Id));

        Assert.True(result.IsSuccess);
        Assert.False(result.IsEligible);
        Assert.Contains(result.HardGateFailures, f => f.Contains("501"));
    }

    [Fact]
    public async Task EvaluateAsync_CandidateMissingRequiredLanguage_ReturnsHardGateFailureAndIneligible()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();
        var jobRepo = new InMemoryJobPostingRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Kavita Reddy");
        profileRepo.Add(profile);

        var job = JobPosting.Create(Guid.NewGuid(), "Telecaller", "Customer outbound support", EngagementMode.FullTime, 3);
        job.JobLanguageRequirements.Add(JobLanguageRequirement.Create(job.Id, languageCode: "ENG", RequirementLevel.Required));
        await jobRepo.AddAsync(job);

        var service = new CandidateJobEligibilityService(profileRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);

        var result = await service.EvaluateAsync(new CandidateJobEligibilityRequest(profile.Id, job.Id));

        Assert.True(result.IsSuccess);
        Assert.False(result.IsEligible);
        Assert.Contains(result.HardGateFailures, f => f.Contains("ENG"));
    }

    [Fact]
    public async Task EvaluateAsync_CandidateMissingDisplayName_ReturnsMissingFieldsWarning()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();
        var jobRepo = new InMemoryJobPostingRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), null); // Missing DisplayName
        profileRepo.Add(profile);

        var job = JobPosting.Create(Guid.NewGuid(), "General Worker", "General labor", EngagementMode.FullTime, 1);
        await jobRepo.AddAsync(job);

        var service = new CandidateJobEligibilityService(profileRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);

        var result = await service.EvaluateAsync(new CandidateJobEligibilityRequest(profile.Id, job.Id));

        Assert.True(result.IsSuccess);
        Assert.Contains("DisplayName", result.MissingFields);
    }

    [Fact]
    public async Task EvaluateAsync_CandidateSatisfiesAllRequirements_ReturnsEligibleWithNoFailuresOrWarnings()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();
        var jobRepo = new InMemoryJobPostingRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Deepak Verma");
        profileRepo.Add(profile);

        var validCred = CandidateCredential.Create(
            profile.Id,
            credentialTypeId: 101,
            issuer: "CertAuthority",
            issueDate: new DateOnly(2024, 1, 1),
            expiryDate: new DateOnly(2028, 1, 1));
        credRepo.Add(validCred);

        var edu = CandidateEducation.Create(profile.Id, "GRADUATE", courseCode: "BTECH");
        eduRepo.Add(edu);

        var skill = CandidateSkill.Create(profile.Id, skillId: 501);
        skillRepo.Add(skill);

        var lang = CandidateLanguage.Create(profile.Id, "ENG");
        langRepo.Add(lang);

        var job = JobPosting.Create(Guid.NewGuid(), "Site Engineer", "Supervise site engineering", EngagementMode.FullTime, 1);
        job.JobCredentialRequirements.Add(JobCredentialRequirement.Create(job.Id, credentialTypeId: 101, RequirementLevel.Required));
        job.JobEducationRequirements.Add(JobEducationRequirement.Create(job.Id, educationLevelCode: "GRADUATE", courseCode: "BTECH", level: RequirementLevel.Required));
        job.JobSkillRequirements.Add(JobSkillRequirement.Create(job.Id, skillId: 501, RequirementLevel.Required));
        job.JobLanguageRequirements.Add(JobLanguageRequirement.Create(job.Id, languageCode: "ENG", RequirementLevel.Required));
        await jobRepo.AddAsync(job);

        var service = new CandidateJobEligibilityService(profileRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);

        var result = await service.EvaluateAsync(new CandidateJobEligibilityRequest(profile.Id, job.Id));

        Assert.True(result.IsSuccess);
        Assert.True(result.IsEligible);
        Assert.Empty(result.HardGateFailures);
        Assert.Empty(result.Warnings);
        Assert.Empty(result.MissingFields);
    }

    #endregion

    #region IW8-147 JobRelevanceScoringService Tests

    private sealed class InMemoryCandidateOccupationRepository : ICandidateOccupationRepository
    {
        private readonly List<CandidateOccupation> _store = new();
        public void Add(CandidateOccupation occupation) => _store.Add(occupation);
        public Task<IReadOnlyList<CandidateOccupation>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CandidateOccupation> list = _store.Where(o => o.CandidateProfileId == candidateProfileId).ToList();
            return Task.FromResult(list);
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateWorkPreferenceRepository : ICandidateWorkPreferenceRepository
    {
        private readonly Dictionary<Guid, CandidateWorkPreference> _store = new();
        public void Set(CandidateWorkPreference preference) => _store[preference.CandidateProfileId] = preference;
        public Task<CandidateWorkPreference?> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            _store.TryGetValue(candidateProfileId, out var pref);
            return Task.FromResult(pref);
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateLocationPreferenceRepository : ICandidateLocationPreferenceRepository
    {
        private readonly List<CandidateLocationPreference> _store = new();
        public void Add(CandidateLocationPreference preference) => _store.Add(preference);
        public Task<IReadOnlyList<CandidateLocationPreference>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CandidateLocationPreference> list = _store.Where(l => l.CandidateProfileId == candidateProfileId).ToList();
            return Task.FromResult(list);
        }
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task ScoreAsync_CandidateNotFound_ReturnsFailResult()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var occRepo = new InMemoryCandidateOccupationRepository();
        var workPrefRepo = new InMemoryCandidateWorkPreferenceRepository();
        var locPrefRepo = new InMemoryCandidateLocationPreferenceRepository();

        var service = new JobRelevanceScoringService(profileRepo, occRepo, workPrefRepo, locPrefRepo);

        var projection = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "TechCorp",
            title: "Developer",
            engagementMode: EngagementMode.FullTime,
            workMode: IndiaWorks.Domain.E06.WorkMode.Onsite);

        var result = await service.ScoreAsync(new JobRelevanceScoringRequest(Guid.NewGuid(), projection));

        Assert.False(result.IsSuccess);
        Assert.Equal("CANDIDATE_NOT_FOUND", result.ErrorCode);
    }

    [Fact]
    public async Task ScoreAsync_MissingCandidateData_DoesNotHardHideJob_ReturnsValidResultWithMissingCodes()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var occRepo = new InMemoryCandidateOccupationRepository();
        var workPrefRepo = new InMemoryCandidateWorkPreferenceRepository();
        var locPrefRepo = new InMemoryCandidateLocationPreferenceRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Fresh Candidate");
        profileRepo.Add(profile);

        var service = new JobRelevanceScoringService(profileRepo, occRepo, workPrefRepo, locPrefRepo);

        var projection = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "TechCorp",
            title: "Entry Level Developer",
            engagementMode: EngagementMode.FullTime,
            workMode: IndiaWorks.Domain.E06.WorkMode.Onsite,
            postedAt: DateTime.UtcNow.AddDays(-2));

        var result = await service.ScoreAsync(new JobRelevanceScoringRequest(profile.Id, projection));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.ExplanationCodes);
        Assert.Contains("ROLE_DATA_MISSING", result.ExplanationCodes);
        Assert.Contains("LOCATION_DATA_MISSING", result.ExplanationCodes);
        Assert.Contains("WORK_PREFERENCE_DATA_MISSING", result.ExplanationCodes);
        Assert.Contains("EXPERIENCE_DATA_MISSING", result.ExplanationCodes);
        Assert.Contains("PAY_DATA_MISSING", result.ExplanationCodes);
        Assert.Contains("FRESHNESS_HIGH", result.ExplanationCodes);
        Assert.Equal(10m, result.Score); // Only freshness score awarded, job is NOT hard-hidden
    }

    [Fact]
    public async Task ScoreAsync_PerfectMatchAcrossAllDimensions_ReturnsHighScoreAndPositiveExplanations()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var occRepo = new InMemoryCandidateOccupationRepository();
        var workPrefRepo = new InMemoryCandidateWorkPreferenceRepository();
        var locPrefRepo = new InMemoryCandidateLocationPreferenceRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Arjun Patel");
        profileRepo.Add(profile);

        var roleIdLong = 105L;
        var specIdLong = 205L;
        var roleGuid = JobRelevanceScoringService.CreateGuidFromId(roleIdLong);
        var specGuid = JobRelevanceScoringService.CreateGuidFromId(specIdLong);
        var geoId = Guid.NewGuid();

        var occupation = CandidateOccupation.Create(profile.Id, roleIdLong, specIdLong, experienceMonths: 36, isPrimary: true);
        occRepo.Add(occupation);

        var locationPref = CandidateLocationPreference.Create(profile.Id, geoId);
        locPrefRepo.Add(locationPref);

        var workPref = CandidateWorkPreference.Create(
            profile.Id,
            preferredEngagementModes: new[] { EngagementMode.FullTime },
            preferredWorkModes: new[] { IndiaWorks.Domain.E06.WorkMode.Onsite },
            expectedMonthlyMin: 40000m,
            expectedMonthlyMax: 60000m);
        workPrefRepo.Set(workPref);

        var service = new JobRelevanceScoringService(profileRepo, occRepo, workPrefRepo, locPrefRepo);

        var projection = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Global Logistics",
            title: "Senior Fleet Supervisor",
            engagementMode: EngagementMode.FullTime,
            workMode: IndiaWorks.Domain.E06.WorkMode.Onsite,
            roleId: roleGuid,
            specialisationId: specGuid,
            minExperienceMonths: 24,
            maxExperienceMonths: 48,
            minSalary: 45000m,
            maxSalary: 70000m,
            primaryGeographyId: geoId,
            postedAt: DateTime.UtcNow.AddDays(-1));

        var result = await service.ScoreAsync(new JobRelevanceScoringRequest(profile.Id, projection));

        Assert.True(result.IsSuccess);
        Assert.Equal(100m, result.Score); // 30 (role+spec) + 20 (loc) + 15 (work pref) + 15 (exp) + 10 (pay) + 10 (freshness)
        Assert.Contains("ROLE_SPECIALISATION_MATCH", result.ExplanationCodes);
        Assert.Contains("LOCATION_MATCH", result.ExplanationCodes);
        Assert.Contains("WORK_PREFERENCE_MATCH", result.ExplanationCodes);
        Assert.Contains("EXPERIENCE_MATCH", result.ExplanationCodes);
        Assert.Contains("PAY_MATCH", result.ExplanationCodes);
        Assert.Contains("FRESHNESS_HIGH", result.ExplanationCodes);
    }

    [Fact]
    public async Task ScoreAsync_RemoteJob_AwardsLocationScoreEvenWithoutMatchingLocationPreference()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var occRepo = new InMemoryCandidateOccupationRepository();
        var workPrefRepo = new InMemoryCandidateWorkPreferenceRepository();
        var locPrefRepo = new InMemoryCandidateLocationPreferenceRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Siddharth Rao");
        profileRepo.Add(profile);

        var service = new JobRelevanceScoringService(profileRepo, occRepo, workPrefRepo, locPrefRepo);

        var projection = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "RemoteFirst Inc",
            title: "Backend Engineer",
            engagementMode: EngagementMode.FullTime,
            workMode: IndiaWorks.Domain.E06.WorkMode.Remote);

        var result = await service.ScoreAsync(new JobRelevanceScoringRequest(profile.Id, projection));

        Assert.True(result.IsSuccess);
        Assert.Equal(20m, result.LocationScore);
        Assert.Contains("REMOTE_ELIGIBLE", result.ExplanationCodes);
    }

    [Fact]
    public async Task ScoreAsync_MatchingRelocationPreference_AwardsRelocationPossibleScore()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var occRepo = new InMemoryCandidateOccupationRepository();
        var workPrefRepo = new InMemoryCandidateWorkPreferenceRepository();
        var locPrefRepo = new InMemoryCandidateLocationPreferenceRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Neha Joshi");
        profileRepo.Add(profile);

        var workPref = CandidateWorkPreference.Create(profile.Id, willingToRelocate: true);
        workPrefRepo.Set(workPref);

        var service = new JobRelevanceScoringService(profileRepo, occRepo, workPrefRepo, locPrefRepo);

        var projection = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Metropolis Works",
            title: "Technician",
            engagementMode: EngagementMode.Contract,
            workMode: IndiaWorks.Domain.E06.WorkMode.Onsite,
            primaryGeographyId: Guid.NewGuid());

        var result = await service.ScoreAsync(new JobRelevanceScoringRequest(profile.Id, projection));

        Assert.True(result.IsSuccess);
        Assert.Equal(12m, result.LocationScore);
        Assert.Contains("LOCATION_RELOCATION_POSSIBLE", result.ExplanationCodes);
    }

    [Fact]
    public async Task ScoreAsync_FresherFriendlyJobWithZeroExperienceCandidate_AwardsFresherMatchScore()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var occRepo = new InMemoryCandidateOccupationRepository();
        var workPrefRepo = new InMemoryCandidateWorkPreferenceRepository();
        var locPrefRepo = new InMemoryCandidateLocationPreferenceRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Aditya Sen");
        profileRepo.Add(profile);

        var occupation = CandidateOccupation.Create(profile.Id, roleId: 99L, experienceMonths: 0);
        occRepo.Add(occupation);

        var service = new JobRelevanceScoringService(profileRepo, occRepo, workPrefRepo, locPrefRepo);

        var projection = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Retail Store",
            title: "Associate",
            engagementMode: EngagementMode.FullTime,
            workMode: IndiaWorks.Domain.E06.WorkMode.Onsite,
            fresherFriendly: true);

        var result = await service.ScoreAsync(new JobRelevanceScoringRequest(profile.Id, projection));

        Assert.True(result.IsSuccess);
        Assert.Equal(15m, result.ExperienceScore);
        Assert.Contains("FRESHER_FRIENDLY_MATCH", result.ExplanationCodes);
    }

    [Fact]
    public async Task ScoreAsync_PayBelowExpectation_ReturnsZeroPayScoreWithExplanation()
    {
        var profileRepo = new InMemoryCandidateProfileRepository();
        var occRepo = new InMemoryCandidateOccupationRepository();
        var workPrefRepo = new InMemoryCandidateWorkPreferenceRepository();
        var locPrefRepo = new InMemoryCandidateLocationPreferenceRepository();

        var profile = CandidateProfile.Create(Guid.NewGuid(), "Sunil Roy");
        profileRepo.Add(profile);

        var workPref = CandidateWorkPreference.Create(profile.Id, expectedMonthlyMin: 80000m);
        workPrefRepo.Set(workPref);

        var service = new JobRelevanceScoringService(profileRepo, occRepo, workPrefRepo, locPrefRepo);

        var projection = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Budget Co",
            title: "Helper",
            engagementMode: EngagementMode.FullTime,
            workMode: IndiaWorks.Domain.E06.WorkMode.Onsite,
            minSalary: 20000m,
            maxSalary: 30000m);

        var result = await service.ScoreAsync(new JobRelevanceScoringRequest(profile.Id, projection));

        Assert.True(result.IsSuccess);
        Assert.Equal(0m, result.PayScore);
        Assert.Contains("PAY_BELOW_EXPECTATION", result.ExplanationCodes);
    }

    [Fact]
    public void JobSearchInputParser_WorkplaceTags_MapToCanonicalWorkModes()
    {
        var parser = new JobSearchInputParser();
        var input = new JobSearchInput(
            WorkModes: new[] { WorkMode.Hybrid },
            WorkplaceTags: new[] { "remote", "ONSITE" });

        var result = parser.Parse(input);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Criteria);
        Assert.Equal(
            new[] { WorkMode.Hybrid, WorkMode.Remote, WorkMode.Onsite }.OrderBy(mode => mode).ToArray(),
            result.Criteria!.WorkModes!.OrderBy(mode => mode).ToArray());
    }

    [Fact]
    public void JobSearchInputParser_UnknownWorkplaceTag_RejectsWithInvalidFilter()
    {
        var parser = new JobSearchInputParser();
        var input = new JobSearchInput(WorkplaceTags: new[] { "MARS" });

        var result = parser.Parse(input);

        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidFilter, result.ErrorCode);
        Assert.Contains("Onsite", result.ErrorMessage);
        Assert.Contains("Remote", result.ErrorMessage);
    }

    [Fact]
    public void JobSearchInputParser_PassesJobFamilyAndWorkContextIdsThrough()
    {
        var parser = new JobSearchInputParser();
        var familyId = Guid.NewGuid();
        var workContextId = Guid.NewGuid();
        var input = new JobSearchInput(
            JobFamilyIds: new[] { familyId },
            WorkContextIds: new[] { workContextId });

        var result = parser.Parse(input);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Criteria);
        Assert.Equal(new[] { familyId }, result.Criteria!.JobFamilyIds);
        Assert.Equal(new[] { workContextId }, result.Criteria.WorkContextIds);
    }

    [Fact]
    public async Task ProjectJobAsync_PopulatesCanonicalJobFamilyAndWorkContext()
    {
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var service = new JobSearchProjectorService(jobRepo, projRepo, NullLogger<JobSearchProjectorService>.Instance);

        var job = JobPosting.Create(
            Guid.NewGuid(),
            "Remote Delivery Driver",
            "Deliver parcels across the region.",
            EngagementMode.FullTime);
        job.Submit();
        job.Publish();

        var family = JobFamily.Create("DELIVERY", "Delivery", 1);
        SetPrivateId(family, nameof(JobFamily.Id), 42L);
        var role = Role.Create("Delivery Driver", "delivery-driver", family.Id, 1);
        SetPrivateId(role, nameof(Role.Id), 101L);
        typeof(Role).GetProperty(nameof(Role.JobFamily))!.SetValue(role, family);

        var context = WorkContext.Create(role.Id, "REMOTE", "Remote");
        SetPrivateId(context, nameof(WorkContext.Id), 501L);

        var postingRole = JobPostingRole.Create(job.Id, role.Id, workContextId: context.Id);
        typeof(JobPostingRole).GetProperty(nameof(JobPostingRole.Role))!.SetValue(postingRole, role);
        typeof(JobPostingRole).GetProperty(nameof(JobPostingRole.WorkContext))!.SetValue(postingRole, context);
        job.JobPostingRole.Add(postingRole);
        await jobRepo.AddAsync(job);

        var result = await service.ProjectJobAsync(job, "Swift Logistics India", isOrgVerified: true);

        Assert.True(result.IsSuccess);
        var stored = await projRepo.GetByJobPostingIdAsync(job.Id);
        Assert.NotNull(stored);
        Assert.Equal("Delivery", stored!.JobFamilyName);
        Assert.Equal("Remote", stored.WorkContextName);
        Assert.NotNull(stored.JobFamilyId);
        Assert.NotNull(stored.WorkContextId);
    }

    private static void SetPrivateId(object entity, string property, long value)
    {
        var propertyInfo = entity.GetType().GetProperty(
            property,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(propertyInfo);
        propertyInfo!.SetValue(entity, value);
}
    #endregion
}



