using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using Xunit;

namespace IndiaWorks.Domain.Tests.E11;

public class CandidateSearchProjectionMigrationTests
{
    [Fact]
    public void CandidateSearchQueryEngine_WithExperienceAndLocationFilters_FiltersAccurately()
    {
        // Arrange
        var c1 = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            displayName: "Candidate Bengaluru",
            experienceMonths: 48,
            currentSalary: 30000m,
            expectedSalary: 40000m,
            city: "Bengaluru",
            state: "Karnataka",
            profileStatus: CandidateProfileStatus.Active,
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
        );

        var c2 = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            displayName: "Candidate Mumbai",
            experienceMonths: 24,
            currentSalary: 25000m,
            expectedSalary: 35000m,
            city: "Mumbai",
            state: "Maharashtra",
            profileStatus: CandidateProfileStatus.Active,
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
        );

        var list = new[] { c1, c2 };

        // Act - filter for min experience 36 months in Bengaluru
        var filter = new CandidateSearchFilter(
            City: "Bengaluru",
            MinExperienceMonths: 36
        );
        var result = CandidateSearchQueryEngine.Execute(list, filter);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value.Items);
        Assert.Equal(c1.Id, result.Value.Items[0].Id);
        Assert.Equal(48, result.Value.Items[0].ExperienceMonths);
    }

    [Fact]
    public void CandidateSearchQueryEngine_StablePagination_PreservesOrderWithoutDuplicatesAcrossPages()
    {
        // Arrange - seed 6 candidates with equal experience
        var candidates = new List<CandidateSearchProjection>();
        for (int i = 0; i < 6; i++)
        {
            candidates.Add(CandidateSearchProjection.Create(
                candidateProfileId: Guid.NewGuid(),
                userAccountId: Guid.NewGuid(),
                displayName: $"Candidate {i}",
                experienceMonths: 24,
                profileStatus: CandidateProfileStatus.Active,
                discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
            ));
        }

        // Act - Request Page 1 (first = 3)
        var page1Result = CandidateSearchQueryEngine.Execute(candidates, filter: null, first: 3);
        Assert.True(page1Result.IsSuccess);
        Assert.NotNull(page1Result.Value);
        Assert.Equal(3, page1Result.Value.Items.Count);
        Assert.True(page1Result.Value.PageInfo.HasNextPage);
        Assert.NotNull(page1Result.Value.PageInfo.EndCursor);

        // Request Page 2 using EndCursor
        var page2Result = CandidateSearchQueryEngine.Execute(candidates, filter: null, first: 3, after: page1Result.Value.PageInfo.EndCursor);
        Assert.True(page2Result.IsSuccess);
        Assert.NotNull(page2Result.Value);
        Assert.Equal(3, page2Result.Value.Items.Count);
        Assert.False(page2Result.Value.PageInfo.HasNextPage);

        // Assert - verify all 6 items were returned across the two pages without any duplicates
        var page1Ids = page1Result.Value.Items.Select(x => x.Id).ToList();
        var page2Ids = page2Result.Value.Items.Select(x => x.Id).ToList();
        var combined = page1Ids.Concat(page2Ids).ToList();

        Assert.Equal(6, combined.Count);
        Assert.Equal(6, combined.Distinct().Count());
        Assert.Empty(page1Ids.Intersect(page2Ids));
    }

    [Fact]
    public void CandidateSearchQueryEngine_WhenNoMatch_ReturnsEmptyResult()
    {
        var candidates = new[]
        {
            CandidateSearchProjection.Create(
                candidateProfileId: Guid.NewGuid(),
                userAccountId: Guid.NewGuid(),
                city: "Pune",
                profileStatus: CandidateProfileStatus.Active,
                discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
            )
        };

        var filter = new CandidateSearchFilter(City: "Chennai");
        var result = CandidateSearchQueryEngine.Execute(candidates, filter);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value.Items);
        Assert.Equal(0, result.Value.TotalCount);
        Assert.False(result.Value.PageInfo.HasNextPage);
    }

    [Fact]
    public void CandidateSearchQueryEngine_WithInvalidFilterOrCursor_ReturnsStableErrorCodes()
    {
        var candidates = new[]
        {
            CandidateSearchProjection.Create(
                candidateProfileId: Guid.NewGuid(),
                userAccountId: Guid.NewGuid(),
                profileStatus: CandidateProfileStatus.Active,
                discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
            )
        };

        // Negative experience filter
        var badFilter1 = new CandidateSearchFilter(MinExperienceMonths: -10);
        var res1 = CandidateSearchQueryEngine.Execute(candidates, badFilter1);
        Assert.False(res1.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.InvalidFilter, res1.ErrorCode);

        // Negative notice period filter
        var badFilter2 = new CandidateSearchFilter(MaxNoticePeriodDays: -5);
        var res2 = CandidateSearchQueryEngine.Execute(candidates, badFilter2);
        Assert.False(res2.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.InvalidFilter, res2.ErrorCode);

        // Malformed cursor string
        var res3 = CandidateSearchQueryEngine.Execute(candidates, null, after: "not-a-valid-base64!!");
        Assert.False(res3.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.InvalidCursor, res3.ErrorCode);

        // Non-existent cursor ID
        var fakeCursor = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"candidate|{Guid.NewGuid():N}"));
        var res4 = CandidateSearchQueryEngine.Execute(candidates, null, after: fakeCursor);
        Assert.False(res4.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.InvalidCursor, res4.ErrorCode);
    }

    [Fact]
    public void CandidateSearchQueryEngine_EnforcesPrivacyGate_NeverReturnsUndiscoverableCandidates()
    {
        // Candidate 1: Discoverable and active
        var searchable = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            displayName: "Searchable Candidate",
            profileStatus: CandidateProfileStatus.Active,
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
        );

        // Candidate 2: Applied jobs only
        var appliedOnly = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            displayName: "Private Candidate",
            profileStatus: CandidateProfileStatus.Active,
            discoverabilityStatus: CandidateDiscoverability.AppliedJobsOnly
        );

        // Candidate 3: Suspended profile
        var suspended = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            displayName: "Suspended Candidate",
            profileStatus: CandidateProfileStatus.Suspended,
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
        );

        var list = new[] { searchable, appliedOnly, suspended };

        var result = CandidateSearchQueryEngine.Execute(list, filter: null);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value.Items);
        Assert.Equal(searchable.Id, result.Value.Items[0].Id);
    }

    [Fact]
    public void CandidateSearchQueryEngine_WithMultiFacetBridgeFilters_ReturnsAccurateMatches()
    {
        var skillId = Guid.NewGuid();
        var credId = Guid.NewGuid();

        var candidate = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            city: "Hyderabad",
            state: "Telangana",
            isIdentityVerified: true,
            noticePeriodDays: 15,
            profileStatus: CandidateProfileStatus.Active,
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
        );
        candidate.AddSkill(skillId, "Welding");
        candidate.AddLanguage("te", "Telugu");
        candidate.AddCredential(credId, "Certified Welder", isVerified: true);
        candidate.AddWorkPreference(WorkMode.Onsite, EngagementMode.FullTime);

        var list = new[] { candidate };

        var filter = new CandidateSearchFilter(
            SkillIds: new[] { skillId },
            LanguageCodes: new[] { "te" },
            CredentialTypeIds: new[] { credId },
            WorkModes: new[] { WorkMode.Onsite },
            VerifiedOnly: true,
            MaxNoticePeriodDays: 30
        );

        var result = CandidateSearchQueryEngine.Execute(list, filter);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value.Items);
        Assert.Equal(candidate.Id, result.Value.Items[0].Id);
    }
}
