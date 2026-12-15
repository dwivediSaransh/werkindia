using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using Xunit;

namespace IndiaWorks.Domain.Tests.E11;

public class CandidateSearchFacetBridgeTests
{
    [Fact]
    public void CreateBridges_WithValidInputs_InstantiatesAndAssociatesFacetBridges()
    {
        // Arrange
        var projection = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            displayName: "Candidate Priya",
            profileStatus: CandidateProfileStatus.Active,
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
        );

        var skillId = Guid.NewGuid();
        var credentialTypeId = Guid.NewGuid();
        var geoId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var specId = Guid.NewGuid();

        // Act
        projection.AddSkill(skillId, "CNC Machine Operation");
        projection.AddLanguage("kn", "Kannada", "Native");
        projection.AddLanguage("en", "English", "Conversational");
        projection.AddCredential(credentialTypeId, "ITI Machinist Certification", isVerified: true);
        projection.AddGeography(geoId, "Bengaluru", "Karnataka", district: "Bengaluru Urban", pincode: "560001", latitude: 12.9716m, longitude: 77.5946m);
        projection.AddRole(roleId, "Machinist", specId, "CNC Turning", isPrimary: true);
        projection.AddWorkPreference(WorkMode.Onsite, EngagementMode.FullTime);
        projection.AddWorkPreference(WorkMode.Hybrid, EngagementMode.Contract);

        // Assert
        Assert.Single(projection.Skills);
        var skill = projection.Skills.First();
        Assert.Equal(skillId, skill.SkillId);
        Assert.Equal("CNC Machine Operation", skill.SkillName);
        Assert.Equal(projection.Id, skill.CandidateSearchProjectionId);

        Assert.Equal(2, projection.Languages.Count);
        Assert.Contains(projection.Languages, l => l.LanguageCode == "kn" && l.Proficiency == "Native");
        Assert.Contains(projection.Languages, l => l.LanguageCode == "en" && l.Proficiency == "Conversational");

        Assert.Single(projection.Credentials);
        var cred = projection.Credentials.First();
        Assert.Equal(credentialTypeId, cred.CredentialTypeId);
        Assert.Equal("ITI Machinist Certification", cred.CredentialTypeName);
        Assert.True(cred.IsVerified);

        Assert.Single(projection.Geographies);
        var geo = projection.Geographies.First();
        Assert.Equal(geoId, geo.GeographyId);
        Assert.Equal("Bengaluru", geo.City);
        Assert.Equal("Karnataka", geo.State);

        Assert.Single(projection.Roles);
        var role = projection.Roles.First();
        Assert.Equal(roleId, role.RoleId);
        Assert.Equal("Machinist", role.RoleName);
        Assert.Equal(specId, role.SpecialisationId);
        Assert.Equal("CNC Turning", role.SpecialisationName);
        Assert.True(role.IsPrimary);

        Assert.Equal(2, projection.WorkPreferences.Count);
        Assert.Contains(projection.WorkPreferences, w => w.WorkMode == WorkMode.Onsite && w.EngagementMode == EngagementMode.FullTime);
        Assert.Contains(projection.WorkPreferences, w => w.WorkMode == WorkMode.Hybrid && w.EngagementMode == EngagementMode.Contract);

        // Verify that no sensitive personal contacts exist on bridge classes
        var bridgeTypes = new[]
        {
            typeof(CandidateSearchSkillBridge),
            typeof(CandidateSearchLanguageBridge),
            typeof(CandidateSearchCredentialBridge),
            typeof(CandidateSearchGeographyBridge),
            typeof(CandidateSearchRoleBridge),
            typeof(CandidateSearchWorkPreferenceBridge)
        };

        var forbiddenWords = new[] { "Phone", "Mobile", "Email", "Aadhaar", "Pan", "Password", "Secret", "Token" };
        foreach (var type in bridgeTypes)
        {
            var propNames = type.GetProperties().Select(p => p.Name).ToList();
            foreach (var forbidden in forbiddenWords)
            {
                Assert.DoesNotContain(propNames, p => p.Equals(forbidden, StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [Fact]
    public void CreateBridges_ThrowsArgumentException_WhenRequiredStringsAreNullOrWhitespace()
    {
        var projId = Guid.NewGuid();

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchSkillBridge.Create(projId, Guid.NewGuid(), "   "));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchLanguageBridge.Create(projId, "", "Hindi"));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchLanguageBridge.Create(projId, "hi", "   "));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchCredentialBridge.Create(projId, Guid.NewGuid(), ""));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchGeographyBridge.Create(projId, Guid.NewGuid(), "", "State"));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchGeographyBridge.Create(projId, Guid.NewGuid(), "City", ""));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchRoleBridge.Create(projId, Guid.NewGuid(), ""));
    }

    [Fact]
    public void BridgeFiltering_MatchesCandidateAcrossMultipleDimensions()
    {
        // Arrange
        var candidate1 = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            profileStatus: CandidateProfileStatus.Active,
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
        );
        var skillPython = Guid.NewGuid();
        var skillDotNet = Guid.NewGuid();
        candidate1.AddSkill(skillPython, "Python");
        candidate1.AddSkill(skillDotNet, ".NET");
        candidate1.AddLanguage("en", "English");
        candidate1.AddWorkPreference(WorkMode.Remote, EngagementMode.FullTime);

        var candidate2 = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            profileStatus: CandidateProfileStatus.Active,
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
        );
        var skillJava = Guid.NewGuid();
        candidate2.AddSkill(skillJava, "Java");
        candidate2.AddLanguage("hi", "Hindi");
        candidate2.AddWorkPreference(WorkMode.Onsite, EngagementMode.FullTime);

        var list = new List<CandidateSearchProjection> { candidate1, candidate2 };

        // Act - filter by Python skill and Remote work mode
        var matched = list
            .Where(c => c.Skills.Any(s => s.SkillId == skillPython) &&
                        c.WorkPreferences.Any(w => w.WorkMode == WorkMode.Remote))
            .ToList();

        // Assert
        Assert.Single(matched);
        Assert.Equal(candidate1.Id, matched[0].Id);

        // Act - filter by non-existent skill returns empty
        var nonExistent = list
            .Where(c => c.Skills.Any(s => s.SkillId == Guid.NewGuid()))
            .ToList();

        Assert.Empty(nonExistent);
    }
}
