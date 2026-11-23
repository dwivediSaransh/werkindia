using System;
using System.Collections.Generic;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E07;
using Xunit;

namespace IndiaWorks.Application.Tests.E07;

public sealed class CandidateJobDiscoveryWorkflowTests
{
    [Fact]
    public void JobSearchInputParser_ValidQueryAndFilters_ParsesCorrectly()
    {
        var parser = new JobSearchInputParser();
        var roleId = Guid.NewGuid();
        var input = new JobSearchInput(
            Query: "Courier Driver",
            RoleIds: new[] { roleId },
            Salary: new SalaryFilterInput(MonthlyMin: 18000m, MonthlyMax: 25000m),
            EngagementTypes: new[] { EngagementMode.FullTime },
            FresherFriendly: true,
            First: 20
        );

        var result = parser.Parse(input);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Criteria);
        Assert.Equal("Courier Driver", result.Criteria.Query);
        Assert.Equal(new[] { roleId }, result.Criteria.RoleIds);
        Assert.Equal(18000m, result.Criteria.MonthlyMinSalary);
        Assert.Equal(25000m, result.Criteria.MonthlyMaxSalary);
        Assert.True(result.Criteria.FresherFriendly);
        Assert.Equal(20, result.Criteria.PageSize);
    }

    [Fact]
    public void JobSearchInputParser_ExceedsMaxPageSize_RejectsInvalidFilter()
    {
        var parser = new JobSearchInputParser();
        var input = new JobSearchInput(
            First: 500 // Exceeds 100 limit
        );

        var result = parser.Parse(input);

        Assert.False(result.IsSuccess);
        Assert.Equal("INVALID_FILTER", result.ErrorCode);
    }

    [Fact]
    public void JobSearchInputParser_InvalidSalary_RejectsContradictoryBounds()
    {
        var parser = new JobSearchInputParser();
        var input = new JobSearchInput(
            Salary: new SalaryFilterInput(MonthlyMin: 50000m, MonthlyMax: 20000m) // Min > Max
        );

        var result = parser.Parse(input);

        Assert.False(result.IsSuccess);
        Assert.Equal("INVALID_FILTER", result.ErrorCode);
    }
}
