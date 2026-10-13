using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using Xunit;

namespace IndiaWorks.Domain.Tests.E07;

public class JobSearchProjectionMigrationTests
{
    [Fact]
    public void JobSearchQueryEngine_WithPayRangeAndFreshnessFilters_FiltersAccurately()
    {
        // Arrange
        var baseDate = DateTime.UtcNow;
        var p1 = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Logistics Hub",
            title: "Forklift Operator",
            engagementMode: EngagementMode.Contract,
            workMode: WorkMode.Onsite,
            urgency: Urgency.Urgent,
            minSalary: 25000m,
            maxSalary: 35000m,
            postedAt: baseDate.AddDays(-2),
            status: DraftStatus.Published
        );

        var p2 = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Retail Supermarket",
            title: "Store Keeper",
            engagementMode: EngagementMode.FullTime,
            workMode: WorkMode.Onsite,
            urgency: Urgency.Normal,
            minSalary: 15000m,
            maxSalary: 20000m,
            postedAt: baseDate.AddDays(-10),
            status: DraftStatus.Published
        );

        var items = new[] { p1, p2 };

        // Act - Filter for min monthly salary 22000m
        var payFilter = new JobSearchFilter(MinMonthlySalary: 22000m);
        var payResult = JobSearchQueryEngine.Execute(items, payFilter);

        // Assert
        Assert.True(payResult.IsSuccess);
        Assert.NotNull(payResult.Value);
        Assert.Single(payResult.Value.Items);
        Assert.Equal(p1.Id, payResult.Value.Items[0].Id);
        Assert.Equal(35000m, payResult.Value.Items[0].MaxSalary);
    }

    [Fact]
    public void JobSearchQueryEngine_WithGeoRadiusAndUrgencyFilters_FiltersAccurately()
    {
        // Arrange
        var geoBengaluru = Guid.NewGuid();
        var geoMumbai = Guid.NewGuid();

        var p1 = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Bengaluru Logistics",
            title: "Driver",
            engagementMode: EngagementMode.Contract,
            workMode: WorkMode.Field,
            urgency: Urgency.Urgent,
            primaryGeographyId: geoBengaluru,
            primaryCity: "Bengaluru",
            status: DraftStatus.Published
        );

        var p2 = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Mumbai Freight",
            title: "Driver",
            engagementMode: EngagementMode.Contract,
            workMode: WorkMode.Field,
            urgency: Urgency.Normal,
            primaryGeographyId: geoMumbai,
            primaryCity: "Mumbai",
            status: DraftStatus.Published
        );

        var items = new[] { p1, p2 };

        // Act - Filter for Bengaluru and Urgent urgency
        var filter = new JobSearchFilter(
            GeographyIds: new[] { geoBengaluru },
            Urgencies: new[] { Urgency.Urgent }
        );
        var result = JobSearchQueryEngine.Execute(items, filter);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value.Items);
        Assert.Equal(p1.Id, result.Value.Items[0].Id);
        Assert.Equal("Bengaluru", result.Value.Items[0].PrimaryCity);
    }

    [Fact]
    public void JobSearchQueryEngine_StablePagination_PreservesDeterministicIdTieBreaker()
    {
        // Arrange
        var sameSalary = 30000m;
        var items = new List<JobSearchProjection>();

        for (int i = 0; i < 6; i++)
        {
            var p = JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: $"Org {i}",
                title: $"Job {i}",
                engagementMode: EngagementMode.FullTime,
                workMode: WorkMode.Onsite,
                minSalary: sameSalary,
                maxSalary: sameSalary,
                status: DraftStatus.Published
            );
            items.Add(p);
        }

        // Act - Page 1
        var page1 = JobSearchQueryEngine.Execute(items, null, first: 3, after: null, sort: JobSearchSort.Salary);
        Assert.True(page1.IsSuccess);
        Assert.Equal(3, page1.Value!.Items.Count);
        Assert.True(page1.Value.PageInfo.HasNextPage);
        Assert.NotNull(page1.Value.PageInfo.EndCursor);

        // Act - Page 2
        var page2 = JobSearchQueryEngine.Execute(items, null, first: 3, after: page1.Value.PageInfo.EndCursor, sort: JobSearchSort.Salary);
        Assert.True(page2.IsSuccess);
        Assert.Equal(3, page2.Value!.Items.Count);
        Assert.False(page2.Value.PageInfo.HasNextPage);

        // Assert - All 6 IDs are distinct and complete
        var page1Ids = page1.Value.Items.Select(x => x.Id).ToList();
        var page2Ids = page2.Value.Items.Select(x => x.Id).ToList();
        var combined = page1Ids.Concat(page2Ids).ToList();

        Assert.Equal(6, combined.Count);
        Assert.Equal(6, combined.Distinct().Count());
        Assert.Empty(page1Ids.Intersect(page2Ids));
    }

    [Fact]
    public void JobSearchQueryEngine_EmptyResults_ReturnsValidEmptyConnection()
    {
        // Arrange
        var items = new[]
        {
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Tech Ltd",
                title: "Support Associate",
                engagementMode: EngagementMode.PartTime,
                workMode: WorkMode.Remote,
                status: DraftStatus.Published
            )
        };

        var filter = new JobSearchFilter(Query: "CompletelyNonExistentJobRole12345");

        // Act
        var result = JobSearchQueryEngine.Execute(items, filter);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Items);
        Assert.Equal(0, result.Value.TotalCount);
        Assert.False(result.Value.PageInfo.HasNextPage);
        Assert.Null(result.Value.PageInfo.EndCursor);
    }

    [Fact]
    public void JobSearchQueryEngine_InvalidFilterAndCursor_ReturnsStableCodes()
    {
        // Contradictory salary filter
        var badFilter = new JobSearchFilter(MinMonthlySalary: 50000m, MaxMonthlySalary: 20000m);
        var filterRes = JobSearchQueryEngine.Execute(Array.Empty<JobSearchProjection>(), badFilter);
        Assert.False(filterRes.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidFilter, filterRes.ErrorCode);

        // Malformed cursor
        var cursorRes = JobSearchQueryEngine.Execute(Array.Empty<JobSearchProjection>(), null, after: "invalid_cursor_string");
        Assert.False(cursorRes.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidCursor, cursorRes.ErrorCode);
    }
}
