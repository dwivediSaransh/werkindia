using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using Xunit;

namespace IndiaWorks.Domain.Tests.E11;

public class CandidateSearchProjectionTests
{
    [Fact]
    public void Create_WithValidInputs_InstantiatesEntityAndReadModelWithoutSecretsOrContact()
    {
        // Arrange
        var candidateProfileId = Guid.NewGuid();
        var userAccountId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var jobFamilyId = Guid.NewGuid();
        var specId = Guid.NewGuid();
        var geoId = Guid.NewGuid();

        // Act
        var projection = CandidateSearchProjection.Create(
            candidateProfileId: candidateProfileId,
            userAccountId: userAccountId,
            displayName: "Candidate John",
            profileStatus: CandidateProfileStatus.Active,
            visibilityStatus: CandidateVisibilityStatus.Limited,
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers,
            roleId: roleId,
            roleName: "Forklift Operator",
            jobFamilyId: jobFamilyId,
            jobFamilyName: "Logistics",
            specialisationId: specId,
            specialisationName: "Heavy Machinery",
            experienceMonths: 36,
            currentSalary: 25000m,
            expectedSalary: 32000m,
            currency: "INR",
            noticePeriodDays: 15,
            primaryGeographyId: geoId,
            city: "Bengaluru",
            state: "Karnataka",
            district: "Bengaluru Urban",
            pincode: "560001",
            latitude: 12.9716m,
            longitude: 77.5946m,
            preferredWorkMode: WorkMode.Onsite,
            preferredEngagementMode: EngagementMode.Contract,
            willingToRelocate: true,
            highestEducationLevel: "Diploma",
            educationFieldOfStudy: "Mechanical Engineering",
            isIdentityVerified: true,
            isMobileVerified: true,
            isEmailVerified: false,
            isCriminalCheckCleared: true,
            profileCompletenessPct: 85,
            verificationFlagsCsv: "IDENTITY_VERIFIED,MOBILE_VERIFIED,POLICE_CLEARED"
        );

        var readModel = projection.ToReadModel();

        // Assert
        Assert.NotEqual(Guid.Empty, projection.Id);
        Assert.Equal(candidateProfileId, projection.CandidateProfileId);
        Assert.Equal(userAccountId, projection.UserAccountId);
        Assert.Equal("Candidate John", projection.DisplayName);
        Assert.Equal(CandidateProfileStatus.Active, projection.ProfileStatus);
        Assert.Equal(CandidateDiscoverability.SearchableVerifiedEmployers, projection.DiscoverabilityStatus);
        Assert.True(projection.IsSearchable);
        Assert.Equal(roleId, projection.RoleId);
        Assert.Equal("Forklift Operator", projection.RoleName);
        Assert.Equal(36, projection.ExperienceMonths);
        Assert.Equal(25000m, projection.CurrentSalary);
        Assert.Equal(32000m, projection.ExpectedSalary);
        Assert.Equal("INR", projection.Currency);
        Assert.Equal(15, projection.NoticePeriodDays);
        Assert.Equal("Bengaluru", projection.City);
        Assert.Equal("Karnataka", projection.State);
        Assert.Equal(WorkMode.Onsite, projection.PreferredWorkMode);
        Assert.Equal(EngagementMode.Contract, projection.PreferredEngagementMode);
        Assert.True(projection.WillingToRelocate);
        Assert.True(projection.IsIdentityVerified);
        Assert.True(projection.IsMobileVerified);
        Assert.False(projection.IsEmailVerified);
        Assert.True(projection.IsCriminalCheckCleared);
        Assert.Equal(85, projection.ProfileCompletenessPct);

        // Read model assertions
        Assert.Equal(projection.Id, readModel.Id);
        Assert.Equal(projection.CandidateProfileId, readModel.CandidateProfileId);
        Assert.Equal(projection.DisplayName, readModel.DisplayName);
        Assert.Equal(3, readModel.VerificationFlags.Count);
        Assert.Contains("IDENTITY_VERIFIED", readModel.VerificationFlags);
        Assert.Contains("MOBILE_VERIFIED", readModel.VerificationFlags);
        Assert.Contains("POLICE_CLEARED", readModel.VerificationFlags);

        // Strict verification: Ensure no sensitive contact/identity properties exist on type
        var projectionProperties = typeof(CandidateSearchProjection).GetProperties().Select(p => p.Name).ToList();
        var readModelProperties = typeof(CandidateSearchReadModel).GetProperties().Select(p => p.Name).ToList();

        var forbiddenNames = new[] { "PhoneNumber", "Phone", "Email", "Aadhaar", "Pan", "Password", "Token", "Secret", "NationalId" };
        foreach (var forbidden in forbiddenNames)
        {
            Assert.DoesNotContain(projectionProperties, p => p.Equals(forbidden, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(readModelProperties, p => p.Equals(forbidden, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Create_ThrowsArgumentException_WhenRequiredIdentifiersMissing()
    {
        Assert.Throws<ArgumentException>(() =>
            CandidateSearchProjection.Create(Guid.Empty, Guid.NewGuid()));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchProjection.Create(Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void Create_ThrowsArgumentException_WhenValuesAreNegativeOrOutOfRange()
    {
        Assert.Throws<ArgumentException>(() =>
            CandidateSearchProjection.Create(Guid.NewGuid(), Guid.NewGuid(), experienceMonths: -1));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchProjection.Create(Guid.NewGuid(), Guid.NewGuid(), currentSalary: -500m));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchProjection.Create(Guid.NewGuid(), Guid.NewGuid(), expectedSalary: -100m));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchProjection.Create(Guid.NewGuid(), Guid.NewGuid(), noticePeriodDays: -5));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchProjection.Create(Guid.NewGuid(), Guid.NewGuid(), profileCompletenessPct: 105));

        Assert.Throws<ArgumentException>(() =>
            CandidateSearchProjection.Create(Guid.NewGuid(), Guid.NewGuid(), profileCompletenessPct: -1));
    }

    [Fact]
    public void Searchability_BecomesFalse_WhenDiscoverabilityOrStatusChanges()
    {
        var projection = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            profileStatus: CandidateProfileStatus.Active,
            discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
        );

        Assert.True(projection.IsSearchable);

        // Turn off discoverability
        projection.UpdateDiscoverability(CandidateDiscoverability.AppliedJobsOnly);
        Assert.False(projection.IsSearchable);

        // Turn on discoverability again
        projection.UpdateDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);
        Assert.True(projection.IsSearchable);

        // Suspend profile
        projection.UpdateProfileStatus(CandidateProfileStatus.Suspended);
        Assert.False(projection.IsSearchable);
    }

    [Fact]
    public void Updates_ApplyModificationsAndAuditTimestamps()
    {
        var projection = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid()
        );

        Assert.Null(projection.UpdatedAt);

        projection.UpdatePrimaryOccupation(
            roleId: Guid.NewGuid(),
            roleName: "CNC Machinist",
            jobFamilyId: null,
            jobFamilyName: null,
            specialisationId: null,
            specialisationName: null,
            experienceMonths: 24,
            currentSalary: 20000m,
            expectedSalary: 28000m,
            currency: "inr"
        );

        Assert.NotNull(projection.UpdatedAt);
        Assert.Equal("CNC Machinist", projection.RoleName);
        Assert.Equal(24, projection.ExperienceMonths);
        Assert.Equal("INR", projection.Currency);

        projection.UpdateLocation(
            primaryGeographyId: Guid.NewGuid(),
            city: "Pune",
            state: "Maharashtra",
            district: "Pune",
            pincode: "411001"
        );
        Assert.Equal("Pune", projection.City);
        Assert.Equal("Maharashtra", projection.State);

        projection.UpdatePreferences(WorkMode.Hybrid, EngagementMode.FullTime, willingToRelocate: true, noticePeriodDays: 30);
        Assert.Equal(WorkMode.Hybrid, projection.PreferredWorkMode);
        Assert.Equal(EngagementMode.FullTime, projection.PreferredEngagementMode);
        Assert.True(projection.WillingToRelocate);
        Assert.Equal(30, projection.NoticePeriodDays);

        projection.UpdateEducation("Graduate", "B.Sc Physics");
        Assert.Equal("Graduate", projection.HighestEducationLevel);
        Assert.Equal("B.Sc Physics", projection.EducationFieldOfStudy);

        projection.UpdateVerification(true, true, true, false, 90, "IDENTITY_VERIFIED,MOBILE_VERIFIED,EMAIL_VERIFIED");
        Assert.True(projection.IsIdentityVerified);
        Assert.True(projection.IsMobileVerified);
        Assert.True(projection.IsEmailVerified);
        Assert.False(projection.IsCriminalCheckCleared);
        Assert.Equal(90, projection.ProfileCompletenessPct);

        projection.TouchLastActive();
        Assert.NotNull(projection.LastActiveAt);
    }

    [Fact]
    public void DeterministicSort_WithIdTieBreaker_PreservesOrderAcrossEqualSortKeys()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        var projections = new List<CandidateSearchProjection>();

        for (int i = 0; i < 5; i++)
        {
            var p = CandidateSearchProjection.Create(
                candidateProfileId: Guid.NewGuid(),
                userAccountId: Guid.NewGuid(),
                roleId: roleId,
                experienceMonths: 24, // equal experience
                profileStatus: CandidateProfileStatus.Active,
                discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
            );
            projections.Add(p);
        }

        // Act - deterministic sort by ExperienceMonths DESC, then Id ASC
        var sorted1 = projections.OrderByDescending(x => x.ExperienceMonths).ThenBy(x => x.Id).ToList();
        var sorted2 = projections.OrderByDescending(x => x.ExperienceMonths).ThenBy(x => x.Id).ToList();

        // Assert
        Assert.Equal(sorted1.Select(x => x.Id), sorted2.Select(x => x.Id));
        Assert.Equal(5, sorted1.Count);
        // Verify unique Id preserves strict order without duplicates
        Assert.Equal(5, sorted1.Select(x => x.Id).Distinct().Count());
    }

    [Fact]
    public void FilterEvaluation_WhenNoCandidateMatches_ReturnsEmptyResult()
    {
        var projections = new List<CandidateSearchProjection>
        {
            CandidateSearchProjection.Create(
                candidateProfileId: Guid.NewGuid(),
                userAccountId: Guid.NewGuid(),
                city: "Bengaluru",
                profileStatus: CandidateProfileStatus.Active,
                discoverabilityStatus: CandidateDiscoverability.SearchableVerifiedEmployers
            )
        };

        var filter = new CandidateSearchFilter(City: "Mumbai");

        var results = projections
            .Where(p => p.IsSearchable && (filter.City == null || p.City == filter.City))
            .ToList();

        Assert.Empty(results);
    }
}
