using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using Xunit;

namespace IndiaWorks.Domain.Tests.E07;

public class JobSearchFacetBridgeTests
{
    [Fact]
    public void CreateBridges_WithValidInputs_InstantiatesAndAssociatesFacetBridges()
    {
        // Arrange
        var projection = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Quick Commerce Ltd",
            title: "Delivery Associate",
            engagementMode: EngagementMode.Contract,
            workMode: WorkMode.Field,
            urgency: Urgency.Urgent,
            status: DraftStatus.Published
        );

        var skillId = Guid.NewGuid();
        var credentialTypeId = Guid.NewGuid();
        var assetTypeId = Guid.NewGuid();
        var geoId = Guid.NewGuid();

        // Act
        projection.AddSkill(skillId, "Two-wheeler Driving", isRequired: true);
        projection.AddLanguage("hi", "Hindi", minProficiency: "Fluent", isRequired: true);
        projection.AddLanguage("en", "English", minProficiency: "Basic", isRequired: false);
        projection.AddCredential(credentialTypeId, "Commercial Driving License", isRequired: true);
        projection.AddAsset(assetTypeId, "Smartphone", isRequired: true);
        projection.AddBenefit(Guid.NewGuid(), "HEALTH_INSURANCE", "Health Insurance");
        projection.AddGeography(geoId, "Pune", "Maharashtra", latitude: 18.5204m, longitude: 73.8567m, isPrimary: false);

        // Assert
        Assert.Single(projection.Skills);
        Assert.Equal(skillId, projection.Skills.First().SkillId);
        Assert.Equal("Two-wheeler Driving", projection.Skills.First().SkillName);
        Assert.True(projection.Skills.First().IsRequired);

        Assert.Equal(2, projection.Languages.Count);
        Assert.Contains(projection.Languages, l => l.LanguageCode == "hi" && l.IsRequired);
        Assert.Contains(projection.Languages, l => l.LanguageCode == "en" && !l.IsRequired);

        Assert.Single(projection.Credentials);
        Assert.Equal(credentialTypeId, projection.Credentials.First().CredentialTypeId);

        Assert.Single(projection.Assets);
        Assert.Equal(assetTypeId, projection.Assets.First().AssetTypeId);

        Assert.Single(projection.Benefits);
        Assert.Equal("HEALTH_INSURANCE", projection.Benefits.First().BenefitCode);

        Assert.Single(projection.Geographies);
        Assert.Equal(geoId, projection.Geographies.First().GeographyId);
        Assert.Equal("Pune", projection.Geographies.First().City);

        // Verify security/privacy: no secrets, recruiter phone, or contact data on bridges
        var bridgeTypes = new[]
        {
            typeof(JobSearchSkillBridge),
            typeof(JobSearchLanguageBridge),
            typeof(JobSearchCredentialBridge),
            typeof(JobSearchAssetBridge),
            typeof(JobSearchBenefitBridge),
            typeof(JobSearchGeographyBridge)
        };

        var forbiddenNames = new[] { "PhoneNumber", "Phone", "Email", "RecruiterName", "RecruiterContact", "Secret", "Password", "Token" };

        foreach (var type in bridgeTypes)
        {
            var props = type.GetProperties().Select(p => p.Name).ToList();
            foreach (var forbidden in forbiddenNames)
            {
                Assert.DoesNotContain(props, p => p.Equals(forbidden, StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [Fact]
    public void SearchQueryEngine_WithBridgeFacetFilters_MatchesExpectedJobs()
    {
        // Arrange
        var p1 = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Quick Mart",
            title: "Store Assistant",
            engagementMode: EngagementMode.Contract,
            workMode: WorkMode.Onsite,
            status: DraftStatus.Published
        );
        var skillA = Guid.NewGuid();
        var skillB = Guid.NewGuid();
        p1.AddSkill(skillA, "Inventory Management", isRequired: true);
        p1.AddLanguage("hi", "Hindi", isRequired: true);
        p1.AddBenefit(Guid.NewGuid(), "PF_ESI", "PF & ESI");

        var p2 = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Express Logistics",
            title: "Rider",
            engagementMode: EngagementMode.Contract,
            workMode: WorkMode.Field,
            status: DraftStatus.Published
        );
        p2.AddSkill(skillB, "Navigation", isRequired: true);
        p2.AddLanguage("kn", "Kannada", isRequired: true);
        p2.AddBenefit(Guid.NewGuid(), "FUEL_ALLOWANCE", "Fuel Allowance");

        var items = new[] { p1, p2 };

        // Act & Assert 1: Filter by skillA
        var skillResult = JobSearchQueryEngine.Execute(items, new JobSearchFilter(SkillIds: new[] { skillA }));
        Assert.True(skillResult.IsSuccess);
        Assert.Single(skillResult.Value!.Items);
        Assert.Equal(p1.Id, skillResult.Value.Items[0].Id);

        // Act & Assert 2: Filter by Language 'kn'
        var langResult = JobSearchQueryEngine.Execute(items, new JobSearchFilter(LanguageCodes: new[] { "kn" }));
        Assert.True(langResult.IsSuccess);
        Assert.Single(langResult.Value!.Items);
        Assert.Equal(p2.Id, langResult.Value.Items[0].Id);

        // Act & Assert 3: Filter by Benefit 'PF_ESI'
        var benefitResult = JobSearchQueryEngine.Execute(items, new JobSearchFilter(BenefitCodes: new[] { "PF_ESI" }));
        Assert.True(benefitResult.IsSuccess);
        Assert.Single(benefitResult.Value!.Items);
        Assert.Equal(p1.Id, benefitResult.Value.Items[0].Id);
    }

    [Fact]
    public void SearchQueryEngine_WithBridgeFilters_MaintainsStablePaginationWithIdTieBreaker()
    {
        // Arrange - Seed multiple rows with identical sort attributes matching the same skill bridge
        var targetSkillId = Guid.NewGuid();
        var commonDate = new DateTime(2026, 10, 2, 12, 0, 0, DateTimeKind.Utc);
        var items = new List<JobSearchProjection>();

        for (int i = 0; i < 4; i++)
        {
            var p = JobSearchProjection.Create(
                jobPostingId: Guid.NewGuid(),
                organisationId: Guid.NewGuid(),
                organisationName: $"Delivery Org {i}",
                title: $"Courier {i}",
                engagementMode: EngagementMode.Contract,
                workMode: WorkMode.Field,
                postedAt: commonDate,
                status: DraftStatus.Published
            );
            p.AddSkill(targetSkillId, "City Driving");
            items.Add(p);
        }

        var filter = new JobSearchFilter(SkillIds: new[] { targetSkillId });

        // Act - Request Page 1 (first 2)
        var page1 = JobSearchQueryEngine.Execute(items, filter, first: 2, after: null);
        Assert.True(page1.IsSuccess);
        Assert.Equal(2, page1.Value!.Items.Count);
        Assert.True(page1.Value.PageInfo.HasNextPage);
        Assert.NotNull(page1.Value.PageInfo.EndCursor);

        // Act - Request Page 2 (next 2)
        var page2 = JobSearchQueryEngine.Execute(items, filter, first: 2, after: page1.Value.PageInfo.EndCursor);
        Assert.True(page2.IsSuccess);
        Assert.Equal(2, page2.Value!.Items.Count);
        Assert.False(page2.Value.PageInfo.HasNextPage);

        // Assert - Distinct across both pages
        var allIds = page1.Value.Items.Select(x => x.Id).Concat(page2.Value.Items.Select(x => x.Id)).ToList();
        Assert.Equal(4, allIds.Count);
        Assert.Equal(4, allIds.Distinct().Count());
    }

    [Fact]
    public void SearchQueryEngine_WithNonMatchingBridgeFilter_ReturnsEmptyConnection()
    {
        // Arrange
        var p = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: Guid.NewGuid(),
            organisationName: "Retail Store",
            title: "Cashier",
            engagementMode: EngagementMode.Contract,
            workMode: WorkMode.Onsite,
            status: DraftStatus.Published
        );
        p.AddLanguage("hi", "Hindi");

        var items = new[] { p };
        var filter = new JobSearchFilter(LanguageCodes: new[] { "ta" }); // Tamil - no match

        // Act
        var result = JobSearchQueryEngine.Execute(items, filter);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!.Items);
        Assert.Equal(0, result.Value.TotalCount);
        Assert.False(result.Value.PageInfo.HasNextPage);
        Assert.Null(result.Value.PageInfo.EndCursor);
    }
}
