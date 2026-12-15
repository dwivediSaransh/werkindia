using IndiaWorks.Domain.E05;
using Xunit;

namespace IndiaWorks.Application.Tests.E05;

public sealed class JobPostingCollectionTests
{
    private static readonly Guid TestOrgId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    #region JobLocation collection

    [Fact]
    public void JobLocation_Create_WithAllFields_SetsProperties()
    {
        var jobPostingId = Guid.NewGuid();
        var location = JobLocation.Create(
            jobPostingId: jobPostingId,
            geographyId: Guid.Parse("33333333-3333-3333-3333-333333333333"),
            addressLine1: "123 Main St",
            addressLine2: "Suite 100",
            postalCode: "110001",
            latitude: 28.6139m,
            longitude: 77.2090m,
            candidateRadiusKm: 10m,
            isPrimary: true);

        Assert.Equal(jobPostingId, location.JobPostingId);
        Assert.Equal(28.6139m, location.Latitude);
        Assert.Equal(77.2090m, location.Longitude);
        Assert.Equal(10m, location.CandidateRadiusKm);
        Assert.True(location.IsPrimary);
        Assert.Equal("123 Main St", location.AddressLine1);
        Assert.Equal("Suite 100", location.AddressLine2);
        Assert.Equal("110001", location.PostalCode);
        Assert.True(location.CreatedAt != default);
    }

    [Fact]
    public void JobLocation_Create_WithoutOptionalFields_SetsDefaults()
    {
        var jobPostingId = Guid.NewGuid();
        var location = JobLocation.Create(jobPostingId);

        Assert.Equal(jobPostingId, location.JobPostingId);
        Assert.Null(location.GeographyId);
        Assert.Null(location.AddressLine1);
        Assert.Null(location.AddressLine2);
        Assert.Null(location.PostalCode);
        Assert.Null(location.Latitude);
        Assert.Null(location.Longitude);
        Assert.Null(location.CandidateRadiusKm);
        Assert.False(location.IsPrimary);
    }

    [Fact]
    public void JobLocation_Create_TrimsAddressFields()
    {
        var jobPostingId = Guid.NewGuid();
        var location = JobLocation.Create(jobPostingId, addressLine1: "  456 Park Ave  ");

        Assert.Equal("456 Park Ave", location.AddressLine1);
    }

    [Fact]
    public void JobLocation_SetPrimary_UpdatesFlag()
    {
        var location = JobLocation.Create(Guid.NewGuid(), isPrimary: false);
        Assert.False(location.IsPrimary);

        location.SetPrimary(true);
        Assert.True(location.IsPrimary);
    }

    [Fact]
    public void JobLocation_SetPrimary_FalseToTrue()
    {
        var location = JobLocation.Create(Guid.NewGuid(), isPrimary: true);
        location.SetPrimary(false);
        Assert.False(location.IsPrimary);
    }

    #endregion

    #region CompensationPackage collection

    [Fact]
    public void CompensationPackage_Create_FixedAmount_SetsProperties()
    {
        var jobPostingId = Guid.NewGuid();
        var package = CompensationPackage.Create(
            jobPostingId,
            CurrencyCode.INR,
            PayFrequency.Monthly,
            fixedGrossAmount: 50000m);

        Assert.Equal(jobPostingId, package.JobPostingId);
        Assert.Equal(CurrencyCode.INR, package.Currency);
        Assert.Equal(PayFrequency.Monthly, package.PayFrequency);
        Assert.Equal(50000m, package.FixedGrossAmount);
        Assert.Null(package.GrossMinAmount);
        Assert.Null(package.GrossMaxAmount);
        Assert.Null(package.InHandAmount);
        Assert.True(package.CreatedAt != default);
    }

    [Fact]
    public void CompensationPackage_Create_RangeAmount_SetsProperties()
    {
        var jobPostingId = Guid.NewGuid();
        var package = CompensationPackage.Create(
            jobPostingId,
            CurrencyCode.INR,
            PayFrequency.Monthly,
            grossMinAmount: 30000m,
            grossMaxAmount: 50000m);

        Assert.Equal(30000m, package.GrossMinAmount);
        Assert.Equal(50000m, package.GrossMaxAmount);
    }

    [Fact]
    public void CompensationPackage_Create_MinExceedsMax_ThrowsArgumentException()
    {
        var jobPostingId = Guid.NewGuid();
        var ex = Assert.Throws<ArgumentException>(() =>
            CompensationPackage.Create(jobPostingId, CurrencyCode.INR, PayFrequency.Monthly,
                grossMinAmount: 50000m, grossMaxAmount: 30000m));
        Assert.Contains("gross min", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CompensationPackage_Create_NegativeFixedAmount_ThrowsArgumentOutOfRangeException()
    {
        var jobPostingId = Guid.NewGuid();
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CompensationPackage.Create(jobPostingId, CurrencyCode.INR, PayFrequency.Monthly,
                fixedGrossAmount: -1000m));
        Assert.Contains("fixed gross", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CompensationPackage_Create_NegativeInHand_ThrowsArgumentOutOfRangeException()
    {
        var jobPostingId = Guid.NewGuid();
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CompensationPackage.Create(jobPostingId, CurrencyCode.INR, PayFrequency.Monthly,
                inHandAmount: -500m));
        Assert.Contains("in-hand", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CompensationPackage_Update_HappyPath_UpdatesFields()
    {
        var jobPostingId = Guid.NewGuid();
        var package = CompensationPackage.Create(
            jobPostingId, CurrencyCode.INR, PayFrequency.Monthly,
            grossMinAmount: 30000m, grossMaxAmount: 50000m);

        var before = DateTime.UtcNow.AddSeconds(-1);
        package.Update(
            CurrencyCode.USD,
            PayFrequency.Monthly,
            fixedGrossAmount: 80000m,
            grossMinAmount: null,
            grossMaxAmount: null,
            inHandAmount: 65000m);

        Assert.Equal(CurrencyCode.USD, package.Currency);
        Assert.Equal(PayFrequency.Monthly, package.PayFrequency);
        Assert.Equal(80000m, package.FixedGrossAmount);
        Assert.Null(package.GrossMinAmount);
        Assert.Null(package.GrossMaxAmount);
        Assert.Equal(65000m, package.InHandAmount);
        Assert.True(package.UpdatedAt >= before);
    }

    [Fact]
    public void CompensationPackage_Update_MinExceedsMax_ThrowsArgumentException()
    {
        var jobPostingId = Guid.NewGuid();
        var package = CompensationPackage.Create(
            jobPostingId, CurrencyCode.INR, PayFrequency.Monthly,
            grossMinAmount: 30000m, grossMaxAmount: 50000m);

        Assert.Throws<ArgumentException>(() =>
            package.Update(CurrencyCode.INR, PayFrequency.Monthly,
                fixedGrossAmount: 0m, grossMinAmount: 60000m, grossMaxAmount: 40000m, inHandAmount: null));
    }

    [Fact]
    public void CompensationPackage_Update_NegativeFixedAmount_ThrowsArgumentOutOfRangeException()
    {
        var jobPostingId = Guid.NewGuid();
        var package = CompensationPackage.Create(
            jobPostingId, CurrencyCode.INR, PayFrequency.Monthly,
            fixedGrossAmount: 50000m);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            package.Update(CurrencyCode.INR, PayFrequency.Monthly,
                fixedGrossAmount: -1000m, grossMinAmount: null, grossMaxAmount: null, inHandAmount: null));
    }

    #endregion

    #region JobPostingRole collection

    [Fact]
    public void JobPostingRole_Create_SetsProperties()
    {
        var jobPostingId = Guid.NewGuid();
        var role = JobPostingRole.Create(
            jobPostingId: jobPostingId,
            roleId: 1,
            specialisationId: 10,
            workContextId: 20);

        Assert.Equal(jobPostingId, role.JobPostingId);
        Assert.Equal(1, role.RoleId);
        Assert.Equal(10, role.SpecialisationId);
        Assert.Equal(20, role.WorkContextId);
    }

    [Fact]
    public void JobPostingRole_Create_WithoutOptionalIds_SetsNull()
    {
        var jobPostingId = Guid.NewGuid();
        var role = JobPostingRole.Create(
            jobPostingId: jobPostingId,
            roleId: 1,
            specialisationId: null,
            workContextId: null);

        Assert.Equal(jobPostingId, role.JobPostingId);
        Assert.Equal(1, role.RoleId);
        Assert.Null(role.SpecialisationId);
        Assert.Null(role.WorkContextId);
    }

    #endregion

    #region Requirement collection consistency

    [Fact]
    public void JobSkillRequirement_Create_SetsProperties()
    {
        var jobPostingId = Guid.NewGuid();
        var skill = JobSkillRequirement.Create(
            jobPostingId, 1, RequirementLevel.Required, ApplicationGate.Block);

        Assert.Equal(jobPostingId, skill.JobPostingId);
        Assert.Equal(1, skill.SkillId);
        Assert.Equal(RequirementLevel.Required, skill.Level);
        Assert.Equal(ApplicationGate.Block, skill.ApplicationGate);
    }

    [Fact]
    public void JobLanguageRequirement_Create_SetsProperties()
    {
        var jobPostingId = Guid.NewGuid();
        var lang = JobLanguageRequirement.Create(
            jobPostingId, "EN", RequirementLevel.Preferred, ApplicationGate.Warn);

        Assert.Equal(jobPostingId, lang.JobPostingId);
        Assert.Equal("EN", lang.LanguageCode);
        Assert.Equal(RequirementLevel.Preferred, lang.Level);
        Assert.Equal(ApplicationGate.Warn, lang.ApplicationGate);
    }

    [Fact]
        public void JobExperienceRequirement_Create_SetsProperties()
        {
            var jobPostingId = Guid.NewGuid();
            var exp = JobExperienceRequirement.Create(jobPostingId, "1");
            Assert.Equal(jobPostingId, exp.JobPostingId);
            Assert.Equal("1", exp.Policy);
            Assert.Equal(RequirementLevel.Required, exp.Level);
        }

    [Fact]
    public void JobCredentialRequirement_Create_SetsProperties()
    {
        var jobPostingId = Guid.NewGuid();
        var cred = JobCredentialRequirement.Create(
            jobPostingId, 1, RequirementLevel.Required);

        Assert.Equal(jobPostingId, cred.JobPostingId);
        Assert.Equal(1, cred.CredentialTypeId);
        Assert.Equal(RequirementLevel.Required, cred.Level);
    }

    [Fact]
    public void JobAssetRequirement_Create_SetsProperties()
    {
        var jobPostingId = Guid.NewGuid();
        var asset = JobAssetRequirement.Create(
            jobPostingId, 1, RequirementLevel.Preferred);

        Assert.Equal(jobPostingId, asset.JobPostingId);
        Assert.Equal(1, asset.AssetTypeId);
        Assert.Equal(RequirementLevel.Preferred, asset.Level);
    }

    #endregion
}