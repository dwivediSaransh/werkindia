using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using IndiaWorks.Application.Features.E15.Implement;
using IndiaWorks.Application.Features.E16;
using IndiaWorks.Application.Features.E16.Implement;
using IndiaWorks.Application.Features.E16.Ports;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E16;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E16;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace IndiaWorks.IntegrationTests.E16;

/// <summary>
/// Focused SQL Server integration coverage for IW8-285: additive empty/upgrade migration,
/// idempotent provider receipts, consent/audit persistence, encrypted contacts, market
/// isolation and anonymisation. Uses the existing local SQL Server fixture only.
/// </summary>
public sealed class AcquisitionLeadPersistenceTests : IClassFixture<SqlServerContainerFixture>
{
    private const string PreviousMigration = "20261230181406_IW8_083_JobRequirementMinimums";
    private const string AcquisitionMigration = "20270102092532_AddAcquisitionLeads";
    private static readonly DateTime FixedNow = new(2027, 1, 2, 9, 30, 0, DateTimeKind.Utc);

    private readonly SqlServerContainerFixture _fixture;

    public AcquisitionLeadPersistenceTests(SqlServerContainerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task EmptyDatabase_Applies_Acquisition_Migration_And_Creates_All_Tables()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();

        Assert.Empty(db.Database.GetPendingMigrations());
        Assert.Contains(AcquisitionMigration, db.Database.GetMigrations());

        var tableCount = await CountTablesAsync();
        Assert.Equal(4, tableCount);
    }

    [Fact]
    public async Task Upgrade_With_Existing_User_Job_And_Application_Preserves_Existing_Records()
    {
        _fixture.ResetDatabase();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_fixture.ConnectionString)
            .Options;

        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync(PreviousMigration);
        await SeedExistingRecordsAsync(db);

        Assert.Equal(1, await db.UserAccounts.CountAsync());
        Assert.Equal(1, await db.CandidateProfiles.CountAsync());
        Assert.Equal(1, await db.Organisations.CountAsync());
        Assert.Equal(1, await db.JobPostings.CountAsync());
        Assert.Equal(1, await db.CandidateApplications.CountAsync());

        await db.Database.MigrateAsync();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(1, await db.UserAccounts.CountAsync());
        Assert.Equal(1, await db.CandidateProfiles.CountAsync());
        Assert.Equal(1, await db.Organisations.CountAsync());
        Assert.Equal(1, await db.JobPostings.CountAsync());
        Assert.Equal(1, await db.CandidateApplications.CountAsync());
        Assert.Equal(4, await CountTablesAsync());
    }

    [Fact]
    public async Task Same_Provider_Event_Is_Idempotent_And_Does_Not_Create_A_Second_Receipt()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();
        var market = await SeedMarketAsync(db, "IN", "Mumbai", "BOM");
        var service = CreateService(db, "IN", new FixedTimeProvider(FixedNow));

        var input = CreateInput(
            market.JobPostingId,
            "candidate@example.com",
            "+919876543210",
            "event-20270102-001");

        var first = await service.RecordLeadAsync(input);
        var duplicate = await service.RecordLeadAsync(input);

        Assert.True(first.IsNew);
        Assert.False(duplicate.IsNew);
        Assert.Equal(first.LeadId, duplicate.LeadId);
        Assert.Equal(first.ReceiptId, duplicate.ReceiptId);
        Assert.Equal(1, await db.AcquisitionLeads.CountAsync());
        Assert.Equal(1, await db.AcquisitionReceipts.CountAsync());
        Assert.Equal(1, await db.AcquisitionAuditEntries.CountAsync());
    }

    [Fact]
    public async Task Consent_Audit_And_Encrypted_Contacts_Are_Persisted_Without_PII_In_Projections()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();
        var market = await SeedMarketAsync(db, "IN", "Mumbai", "BOM");
        var service = CreateService(db, "IN", new FixedTimeProvider(FixedNow));

        var input = CreateInput(
            market.JobPostingId,
            "candidate@example.com",
            "+919876543210",
            "event-consent-001");
        var result = await service.RecordLeadAsync(input);
        Assert.True(result.IsNew);

        var lead = await db.AcquisitionLeads
            .Include(x => x.Consents)
            .SingleAsync(x => x.Id == result.LeadId);

        Assert.Equal(AcquisitionLeadState.New, lead.State);
        Assert.Equal(AcquisitionMatchStatus.Unmatched, lead.MatchStatus);
        Assert.Null(lead.ReviewReason);
        Assert.Equal("IN", lead.CountryCode);
        Assert.Equal(market.GeographyId, lead.GeographyId);

        var marketing = lead.Consents.Single(x => x.Purpose == AcquisitionConsentPurpose.Marketing);
        var followUp = lead.Consents.Single(x => x.Purpose == AcquisitionConsentPurpose.FollowUp);
        Assert.Equal(AcquisitionConsentStatus.Granted, marketing.Status);
        Assert.Equal("marketing-v1", marketing.NoticeVersion);
        Assert.Equal(FixedNow, marketing.GrantedAt);
        Assert.Equal(AcquisitionConsentStatus.Granted, followUp.Status);
        Assert.Equal("followup-v1", followUp.NoticeVersion);
        Assert.Equal(FixedNow, followUp.GrantedAt);

        Assert.NotEqual("candidate@example.com", lead.ContactEmailEncrypted);
        Assert.NotEqual("+919876543210", lead.ContactPhoneEncrypted);
        Assert.Equal(Sha256Hex("candidate@example.com"), lead.ContactEmailHash);
        Assert.Equal(Sha256Hex("919876543210"), lead.ContactPhoneHash);

        var audit = await db.AcquisitionAuditEntries.AsNoTracking().SingleAsync(x => x.LeadId == lead.Id);
        Assert.Equal("Intake", audit.EventType);
        Assert.Equal("Processed", audit.Outcome);
        Assert.Equal("IntakeProcessed", audit.Reason);
        Assert.Equal("corr-event-consent-001", audit.CorrelationId);
        Assert.Null(audit.ErrorCode);

        var projections = await new EfAcquisitionLeadRepository(db).ListLeadsAsync(10, default);
        var projected = Assert.Single(projections);
        Assert.Equal(lead.Id, projected.LeadId);
        Assert.Equal("IN", projected.CountryCode);
        Assert.Equal(AcquisitionMatchStatus.Unmatched, projected.MatchStatus);
        Assert.Equal(FixedNow, projected.CreatedAt);

        await using var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT ContactEmailEncrypted, ContactPhoneEncrypted FROM dbo.AcquisitionLeads WHERE Id = @id";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "id";
        parameter.Value = lead.Id;
        command.Parameters.Add(parameter);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        var storedEmail = reader.GetString(0);
        var storedPhone = reader.GetString(1);
        Assert.DoesNotContain("candidate@example.com", storedEmail);
        Assert.DoesNotContain("9876543210", storedPhone);
    }

    [Fact]
    public async Task Market_Mismatch_Fails_Closed_And_Writes_Nothing()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();
        var japan = await SeedMarketAsync(db, "JP", "Tokyo", "TYO");
        var service = CreateService(db, "IN,JP", new FixedTimeProvider(FixedNow));

        var input = CreateInput(
            japan.JobPostingId,
            "candidate@example.com",
            "+919876543210",
            "event-mismatch-001",
            countryCode: "IN");

        var error = await Assert.ThrowsAsync<AcquisitionMarketMismatchException>(
            () => service.RecordLeadAsync(input));
        Assert.Equal("ACQUISITION_MARKET_MISMATCH", error.ErrorCode);
        Assert.Equal("IN", error.SuppliedCountryCode);
        Assert.Equal("JP", error.CanonicalCountryCode);
        Assert.Equal(0, await db.AcquisitionLeads.CountAsync());
        Assert.Equal(0, await db.AcquisitionReceipts.CountAsync());
        Assert.Equal(0, await db.AcquisitionAuditEntries.CountAsync());
    }

    [Fact]
    public async Task Second_Country_Fixture_Uses_Canonical_Geography_And_Does_Not_Affect_India_Records()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();
        var india = await SeedMarketAsync(db, "IN", "Mumbai", "BOM");
        var japan = await SeedMarketAsync(db, "JP", "Tokyo", "TYO");
        var service = CreateService(db, "IN,JP", new FixedTimeProvider(FixedNow));

        var indiaLead = await service.RecordLeadAsync(CreateInput(
            india.JobPostingId,
            "india@example.com",
            "+919876543211",
            "event-in-001"));

        var japanLead = await service.RecordLeadAsync(CreateInput(
            japan.JobPostingId,
            "japan@example.com",
            "+819012345678",
            "event-jp-001",
            countryCode: "JP"));

        Assert.True(indiaLead.IsNew);
        Assert.True(japanLead.IsNew);
        Assert.Equal("IN", (await db.AcquisitionLeads.AsNoTracking().SingleAsync(x => x.Id == indiaLead.LeadId)).CountryCode);
        Assert.Equal("JP", (await db.AcquisitionLeads.AsNoTracking().SingleAsync(x => x.Id == japanLead.LeadId)).CountryCode);
        Assert.Equal(india.GeographyId, (await db.AcquisitionLeads.AsNoTracking().SingleAsync(x => x.Id == indiaLead.LeadId)).GeographyId);
        Assert.Equal(japan.GeographyId, (await db.AcquisitionLeads.AsNoTracking().SingleAsync(x => x.Id == japanLead.LeadId)).GeographyId);
        Assert.Equal(2, await db.AcquisitionLeads.CountAsync());

        var indiaOnly = CreateService(db, "IN", new FixedTimeProvider(FixedNow));
        var blocked = await Assert.ThrowsAsync<AcquisitionMarketNotEnabledException>(
            () => indiaOnly.RecordLeadAsync(CreateInput(
                japan.JobPostingId,
                "blocked@example.com",
                "+819099998888",
                "event-jp-blocked",
                countryCode: "JP")));
        Assert.Equal("ACQUISITION_MARKET_NOT_ENABLED", blocked.ErrorCode);
        Assert.Equal(2, await db.AcquisitionLeads.CountAsync());
        Assert.Equal(2, await db.AcquisitionReceipts.CountAsync());
    }

    [Fact]
    public async Task Same_Identity_With_A_Different_Event_Is_Routed_To_Review_Without_Merging()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();
        var market = await SeedMarketAsync(db, "IN", "Mumbai", "BOM");
        var service = CreateService(db, "IN", new FixedTimeProvider(FixedNow));

        var first = await service.RecordLeadAsync(CreateInput(
            market.JobPostingId,
            "repeat@example.com",
            "+919876543220",
            "event-repeat-001"));

        var conflict = await new EfAcquisitionLeadRepository(db).FindIdentityConflictAsync(
            null,
            null,
            Sha256Hex("repeat@example.com"),
            Sha256Hex("919876543220"),
            default);
        Assert.True(conflict);

        var duplicateIdentity = await service.RecordLeadAsync(CreateInput(
            market.JobPostingId,
            "repeat@example.com",
            "+919876543220",
            "event-repeat-002"));

        Assert.True(first.IsNew);
        Assert.True(duplicateIdentity.IsNew);
        Assert.NotEqual(first.LeadId, duplicateIdentity.LeadId);
        Assert.Equal(AcquisitionLeadState.New, (await db.AcquisitionLeads.AsNoTracking().SingleAsync(x => x.Id == first.LeadId)).State);
        var reviewed = await db.AcquisitionLeads.AsNoTracking().SingleAsync(x => x.Id == duplicateIdentity.LeadId);
        Assert.Equal(AcquisitionLeadState.NeedsReview, reviewed.State);
        Assert.Contains("IdentityConflict", reviewed.ReviewReason);
        Assert.Equal(2, await db.AcquisitionLeads.CountAsync());
        Assert.Equal(2, await db.AcquisitionReceipts.CountAsync());
        Assert.Equal(2, await db.AcquisitionAuditEntries.CountAsync());
    }

    [Fact]
    public async Task Anonymisation_Clears_Contact_PII_And_Keeps_Audit_History()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();
        var market = await SeedMarketAsync(db, "IN", "Mumbai", "BOM");
        var service = CreateService(db, "IN", new FixedTimeProvider(FixedNow));

        var result = await service.RecordLeadAsync(CreateInput(
            market.JobPostingId,
            "anonymise@example.com",
            "+919876543230",
            "event-anonymise-001"));

        var lead = await db.AcquisitionLeads.SingleAsync(x => x.Id == result.LeadId);
        lead.Anonymize(FixedNow, "retention-policy");
        await db.SaveChangesAsync();

        var anonymised = await db.AcquisitionLeads.AsNoTracking().SingleAsync(x => x.Id == result.LeadId);
        Assert.Equal(AcquisitionLeadState.Anonymized, anonymised.State);
        Assert.Equal(FixedNow, anonymised.AnonymizedAt);
        Assert.Equal("retention-policy", anonymised.AnonymizationReason);
        Assert.Null(anonymised.ContactEmailEncrypted);
        Assert.Null(anonymised.ContactPhoneEncrypted);
        Assert.Null(anonymised.ContactEmailHash);
        Assert.Null(anonymised.ContactPhoneHash);
        Assert.Equal(1, await db.AcquisitionAuditEntries.CountAsync(x => x.LeadId == result.LeadId));
    }

    [Fact]
    public async Task Verified_Candidate_And_Employer_Links_Are_Recorded_For_Both_Lead_Types()
    {
        _fixture.ResetDatabase();
        await using var db = await CreateDatabaseAsync();
        var market = await SeedMarketAsync(db, "IN", "Mumbai", "BOM");
        var user = UserAccount.Create("Verified Candidate");
        var profile = CandidateProfile.Create(user.Id, "Verified Candidate");
        db.UserAccounts.Add(user);
        db.CandidateProfiles.Add(profile);
        await db.SaveChangesAsync();

        var service = CreateService(db, "IN", new FixedTimeProvider(FixedNow));

        var candidateLead = await service.RecordLeadAsync(CreateInput(
            market.JobPostingId,
            "candidate@example.com",
            "+919876543210",
            "event-verified-candidate",
            candidateProfileId: profile.Id));

        var employerLead = await service.RecordLeadAsync(CreateInput(
            market.JobPostingId,
            "employer@example.com",
            "+919876543211",
            "event-verified-employer",
            leadType: AcquisitionLeadType.EmployerEnquiry,
            organisationId: market.OrganisationId));

        var candidate = await db.AcquisitionLeads.AsNoTracking().SingleAsync(x => x.Id == candidateLead.LeadId);
        var employer = await db.AcquisitionLeads.AsNoTracking().SingleAsync(x => x.Id == employerLead.LeadId);

        Assert.Equal(AcquisitionLeadType.CandidateInterest, candidate.LeadType);
        Assert.Equal(AcquisitionMatchStatus.VerifiedCandidate, candidate.MatchStatus);
        Assert.Equal(profile.Id, candidate.CandidateProfileId);
        Assert.Null(candidate.OrganisationId);

        Assert.Equal(AcquisitionLeadType.EmployerEnquiry, employer.LeadType);
        Assert.Equal(AcquisitionMatchStatus.VerifiedOrganisation, employer.MatchStatus);
        Assert.Equal(market.OrganisationId, employer.OrganisationId);
        Assert.Null(employer.CandidateProfileId);

        Assert.Equal(2, await db.AcquisitionLeads.CountAsync());
        Assert.Equal(2, await db.AcquisitionReceipts.CountAsync());
        Assert.Equal(2, await db.AcquisitionAuditEntries.CountAsync());
    }

    private async Task<AppDbContext> CreateDatabaseAsync()
    {
        _fixture.ResetDatabase();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_fixture.ConnectionString)
            .Options;
        var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
        return db;
    }

    private async Task<int> CountTablesAsync()
    {
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(_fixture.ConnectionString)
            .Options);
        await using var connection = db.Database.GetDbConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COUNT(*) FROM sys.tables WHERE name IN " +
            "('AcquisitionLeads','AcquisitionLeadConsents','AcquisitionReceipts','AcquisitionAuditEntries')";
        return (int)(await command.ExecuteScalarAsync())!;
    }

    private static async Task SeedExistingRecordsAsync(AppDbContext db)
    {
        var user = UserAccount.Create("Existing Candidate");
        var profile = CandidateProfile.Create(user.Id, "Existing Candidate");
        var organisation = Organisation.Create("Existing Employer");
        var job = JobPosting.Create(organisation.Id, "Existing Job", "Existing description", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        var application = CandidateApplication.Create(profile.Id, job.Id);

        db.UserAccounts.Add(user);
        db.CandidateProfiles.Add(profile);
        db.Organisations.Add(organisation);
        db.JobPostings.Add(job);
        db.CandidateApplications.Add(application);
        await db.SaveChangesAsync();
    }

    private sealed record MarketSeed(Guid OrganisationId, Guid JobPostingId, Guid GeographyId);

    private static async Task<MarketSeed> SeedMarketAsync(
        AppDbContext db,
        string countryCode,
        string cityName,
        string cityCode)
    {
        var country = Geography.Create(
            GeographyType.Country,
            countryCode == "IN" ? "India" : "Japan",
            countryCode);
        var city = Geography.Create(GeographyType.City, cityName, cityCode, country.Id);
        var organisation = Organisation.Create("Test Employer");
        var job = JobPosting.Create(
            organisation.Id,
            $"Test {countryCode} job",
            "Test description",
            EngagementMode.FullTime);
        job.Submit();
        job.Publish();

        db.Geographies.AddRange(country, city);
        db.Organisations.Add(organisation);
        db.JobPostings.Add(job);
        db.JobLocations.Add(JobLocation.Create(job.Id, city.Id, isPrimary: true));
        await db.SaveChangesAsync();

        return new MarketSeed(organisation.Id, job.Id, city.Id);
    }

    private static AcquisitionIntakeService CreateService(AppDbContext db, string allowedCountries, TimeProvider clock)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["IndiaWorks:PiiEncryptionKey"] = Convert.ToBase64String(
                    Enumerable.Repeat((byte)7, 32).ToArray())
            })
            .Build();
        var pii = new PiiProtector(configuration, NullLogger<PiiProtector>.Instance);
        var directory = new EfAcquisitionDirectoryReaders(db);
        return new AcquisitionIntakeService(
            new EfAcquisitionLeadRepository(db),
            directory,
            directory,
            directory,
            pii,
            clock,
            Options.Create(new AcquisitionMarketOptions { AllowedCountryCodes = allowedCountries }));
    }

    private static AcquisitionLeadInput CreateInput(
        Guid jobPostingId,
        string email,
        string phone,
        string sourceEventId,
        string countryCode = "IN",
        AcquisitionLeadType? leadType = null,
        Guid? organisationId = null,
        Guid? candidateProfileId = null)
    {
        return new AcquisitionLeadInput(
            leadType ?? AcquisitionLeadType.CandidateInterest,
            AcquisitionSource.MetaInstantForm,
            "meta-test-account",
            sourceEventId,
            "campaign-2027-01",
            jobPostingId,
            organisationId,
            candidateProfileId,
            "Test Candidate",
            email,
            phone,
            countryCode,
            "marketing-v1",
            true,
            FixedNow,
            "followup-v1",
            true,
            FixedNow,
            "corr-" + sourceEventId);
    }

    private static string Sha256Hex(string value)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private sealed class FixedTimeProvider(DateTime utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utcNow, TimeSpan.Zero);
    }
}
