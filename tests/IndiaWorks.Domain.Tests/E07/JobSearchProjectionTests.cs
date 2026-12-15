using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using Xunit;

namespace IndiaWorks.Domain.Tests.E07;

public class JobSearchProjectionTests
{
    [Fact]
    public void Create_WithValidInputs_InstantiatesEntityAndReadModelWithoutSecretsOrContact()
    {
        // Arrange
        var jobPostingId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var geoId = Guid.NewGuid();

        // Act
        var projection = JobSearchProjection.Create(
            jobPostingId: jobPostingId,
            organisationId: orgId,
            organisationName: "Acme Logistics",
            title: "Forklift Operator",
            engagementMode: EngagementMode.Contract,
            workMode: WorkMode.Onsite,
            urgency: Urgency.Urgent,
            isOrganisationVerified: true,
            directEmployer: true,
            sourceType: "DIRECT",
            roleId: roleId,
            roleName: "Forklift Driver",
            minExperienceMonths: 12,
            maxExperienceMonths: 36,
            fresherFriendly: false,
            minSalary: 25000m,
            maxSalary: 35000m,
            payFrequency: PayFrequency.Monthly,
            currency: "INR",
            hasBonus: true,
            hasIncentive: false,
            primaryGeographyId: geoId,
            primaryCity: "Bengaluru",
            primaryState: "Karnataka",
            hasImmediateCall: true,
            hasWhatsAppContact: true,
            status: DraftStatus.Published
        );

        var readModel = projection.ToReadModel();

        // Assert
        Assert.NotEqual(Guid.Empty, projection.Id);
        Assert.Equal(jobPostingId, projection.JobPostingId);
        Assert.Equal(orgId, projection.OrganisationId);
        Assert.Equal("Acme Logistics", projection.OrganisationName);
        Assert.Equal("Forklift Operator", projection.Title);
        Assert.Equal(EngagementMode.Contract, projection.EngagementMode);
        Assert.Equal(WorkMode.Onsite, projection.WorkMode);
        Assert.Equal(Urgency.Urgent, projection.Urgency);
        Assert.True(projection.IsOrganisationVerified);
        Assert.True(projection.DirectEmployer);
        Assert.Equal(25000m, projection.MinSalary);
        Assert.Equal(35000m, projection.MaxSalary);
        Assert.Equal(DraftStatus.Published, projection.Status);
        Assert.True(projection.HasImmediateCall);
        Assert.True(projection.HasWhatsAppContact);

        // Verify read model mapping
        Assert.Equal(projection.Id, readModel.Id);
        Assert.Equal(projection.JobPostingId, readModel.JobPostingId);
        Assert.Equal(projection.Title, readModel.Title);
        Assert.Equal(projection.OrganisationName, readModel.OrganisationName);

        // Verify that sensitive contact details and secrets do not exist on the type
        var projectionProperties = typeof(JobSearchProjection).GetProperties().Select(p => p.Name).ToList();
        var readModelProperties = typeof(JobSearchReadModel).GetProperties().Select(p => p.Name).ToList();

        var forbiddenNames = new[] { "PhoneNumber", "Phone", "Email", "RecruiterName", "RecruiterContact", "Secret", "Password", "Token" };
        foreach (var forbidden in forbiddenNames)
        {
            Assert.DoesNotContain(projectionProperties, p => p.Equals(forbidden, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(readModelProperties, p => p.Equals(forbidden, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Create_ThrowsArgumentException_WhenSalaryRangeIsContradictory()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Acme",
                title: "Driver",
                engagementMode: EngagementMode.Contract,
                workMode: WorkMode.Onsite,
                minSalary: 50000m,
                maxSalary: 20000m // Invalid: min > max
            ));
    }

    [Fact]
    public void Create_ThrowsArgumentException_WhenExperienceRangeIsContradictory()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() =>
            JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: "Acme",
                title: "Driver",
                engagementMode: EngagementMode.Contract,
                workMode: WorkMode.Onsite,
                minExperienceMonths: 24,
                maxExperienceMonths: 12 // Invalid: min > max
            ));
    }

    [Fact]
    public void SearchQueryEngine_WithEqualSortValues_MaintainsStablePaginationWithIdTieBreaker()
    {
        // Arrange - Seed 5 items with identical posted dates and salaries
        var commonDate = new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc);
        var items = new List<JobSearchProjection>();

        for (int i = 0; i < 5; i++)
        {
            var p = JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: $"Org {i}",
                title: $"Delivery Executive {i}",
                engagementMode: EngagementMode.Contract,
                workMode: WorkMode.Onsite,
                minSalary: 20000m,
                maxSalary: 20000m,
                postedAt: commonDate
            );
            items.Add(p);
        }

        // Act - Request Page 1 (first 2)
        var page1Result = JobSearchQueryEngine.Execute(items, null, first: 2, after: null, sort: JobSearchSort.Newest);
        Assert.True(page1Result.IsSuccess);
        Assert.NotNull(page1Result.Value);
        Assert.Equal(2, page1Result.Value.Items.Count);
        Assert.True(page1Result.Value.PageInfo.HasNextPage);
        Assert.NotNull(page1Result.Value.PageInfo.EndCursor);

        // Act - Request Page 2 (next 2) using end cursor
        var page2Result = JobSearchQueryEngine.Execute(items, null, first: 2, after: page1Result.Value.PageInfo.EndCursor, sort: JobSearchSort.Newest);
        Assert.True(page2Result.IsSuccess);
        Assert.NotNull(page2Result.Value);
        Assert.Equal(2, page2Result.Value.Items.Count);
        Assert.True(page2Result.Value.PageInfo.HasNextPage);

        // Act - Request Page 3 (final 1)
        var page3Result = JobSearchQueryEngine.Execute(items, null, first: 2, after: page2Result.Value.PageInfo.EndCursor, sort: JobSearchSort.Newest);
        Assert.True(page3Result.IsSuccess);
        Assert.NotNull(page3Result.Value);
        Assert.Single(page3Result.Value.Items);
        Assert.False(page3Result.Value.PageInfo.HasNextPage);

        // Assert - No duplicates or omissions across all 3 pages
        var allPagedIds = page1Result.Value.Items.Select(x => x.Id)
            .Concat(page2Result.Value.Items.Select(x => x.Id))
            .Concat(page3Result.Value.Items.Select(x => x.Id))
            .ToList();

        Assert.Equal(5, allPagedIds.Count);
        Assert.Equal(5, allPagedIds.Distinct().Count());
    }

    [Fact]
    public void SearchQueryEngine_WithNonMatchingFilter_ReturnsEmptyConnectionWithValidPageInfo()
    {
        // Arrange
        var p = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Tech Corp",
            title: "Java Developer",
            engagementMode: EngagementMode.Contract,
            workMode: WorkMode.Onsite,
            minSalary: 30000m,
            maxSalary: 40000m
        );
        var items = new[] { p };

        var filter = new JobSearchFilter(Query: "UnicornAstronaut");

        // Act
        var result = JobSearchQueryEngine.Execute(items, filter);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value.Items);
        Assert.Equal(0, result.Value.TotalCount);
        Assert.False(result.Value.PageInfo.HasNextPage);
        Assert.False(result.Value.PageInfo.HasPreviousPage);
        Assert.Null(result.Value.PageInfo.StartCursor);
        Assert.Null(result.Value.PageInfo.EndCursor);
    }

    [Fact]
    public void SearchQueryEngine_WithContradictorySalaryFilter_ReturnsInvalidFilterErrorCode()
    {
        // Arrange
        var items = Array.Empty<JobSearchProjection>();
        var filter = new JobSearchFilter(MinMonthlySalary: 50000m, MaxMonthlySalary: 30000m);

        // Act
        var result = JobSearchQueryEngine.Execute(items, filter);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidFilter, result.ErrorCode);
    }

    [Fact]
    public void SearchQueryEngine_WithNegativeExperienceFilter_ReturnsInvalidFilterErrorCode()
    {
        // Arrange
        var items = Array.Empty<JobSearchProjection>();
        var filter = new JobSearchFilter(MaxExperienceMonths: -5);

        // Act
        var result = JobSearchQueryEngine.Execute(items, filter);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidFilter, result.ErrorCode);
    }

    [Fact]
    public void SearchQueryEngine_WithMalformedCursor_ReturnsInvalidCursorErrorCode()
    {
        // Arrange
        var items = Array.Empty<JobSearchProjection>();

        // Act
        var result = JobSearchQueryEngine.Execute(items, null, after: "not-a-valid-base64-cursor!!!");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchErrorCodes.InvalidCursor, result.ErrorCode);
    }
}
