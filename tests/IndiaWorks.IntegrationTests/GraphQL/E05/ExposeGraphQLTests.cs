using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E03.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E13.Add;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E13;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E05;

public sealed class ExposeGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly Guid DraftLocalityId = Guid.Parse("b47a892b-af78-466c-a0d8-ba25b31ea6eb");
    private static readonly Guid DraftCityId = Guid.Parse("cd0a827b-c450-4eac-983f-7380a738c2e1");
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ExposeGraphQLTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:IndiaWorksDb"] = "Server=localhost;Database=IndiaWorks_Test;Trusted_Connection=True;TrustServerCertificate=True;"
                });
            });
            builder.ConfigureServices(collection =>
            {
                collection.AddSingleton<FakeOrganisationRepository>();
                collection.AddSingleton<FakeOrganisationMembershipRepository>();
                collection.AddScoped<IOrganisationRepository>(sp => sp.GetRequiredService<FakeOrganisationRepository>());
                collection.AddScoped<IOrganisationMembershipRepository>(sp => sp.GetRequiredService<FakeOrganisationMembershipRepository>());
                collection.AddScoped<IJobPublicationStore, TestJobPublicationStore>();
                collection.AddSingleton<IndiaWorks.Application.Features.E07.Implement.IJobSearchProjectionRepository, TestJobProjectionStore>();
                collection.AddSingleton<FakeJobPostingRepository>();
                collection.AddScoped<IJobPostingRepository>(sp => sp.GetRequiredService<FakeJobPostingRepository>());
                collection.AddSingleton<FakeJobPostingRoleRepository>();
                collection.AddScoped<IJobPostingRoleRepository>(sp => sp.GetRequiredService<FakeJobPostingRoleRepository>());
                collection.AddSingleton<FakeTaxonomyLookupRepository>();
                collection.AddScoped<ITaxonomyLookupRepository>(sp => sp.GetRequiredService<FakeTaxonomyLookupRepository>());
                collection.AddScoped<IRoleTemplateTaxonomyReader, FakeRoleTemplateTaxonomyReader>();
                collection.AddSingleton<FakeJobLocationRepository>();
                collection.AddScoped<IJobLocationRepository>(sp => sp.GetRequiredService<FakeJobLocationRepository>());
                collection.AddScoped<IJobDraftLocationStore, FakeDraftLocationStore>();
                collection.AddSingleton<FakeCompensationPackageRepository>();
                collection.AddScoped<ICompensationPackageRepository>(sp => sp.GetRequiredService<FakeCompensationPackageRepository>());
                collection.AddSingleton<FakeJobSkillRequirementRepository>();
                collection.AddScoped<IJobSkillRequirementRepository>(sp => sp.GetRequiredService<FakeJobSkillRequirementRepository>());
                collection.AddSingleton<FakeJobLanguageRequirementRepository>();
                collection.AddScoped<IJobLanguageRequirementRepository>(sp => sp.GetRequiredService<FakeJobLanguageRequirementRepository>());
                collection.AddSingleton<FakeJobExperienceRequirementRepository>();
                collection.AddScoped<IJobExperienceRequirementRepository>(sp => sp.GetRequiredService<FakeJobExperienceRequirementRepository>());
                collection.AddSingleton<FakeJobCredentialRequirementRepository>();
                collection.AddScoped<IJobCredentialRequirementRepository>(sp => sp.GetRequiredService<FakeJobCredentialRequirementRepository>());
                collection.AddSingleton<FakeJobEducationRequirementRepository>();
                collection.AddScoped<IJobEducationRequirementRepository>(sp => sp.GetRequiredService<FakeJobEducationRequirementRepository>());
                collection.AddSingleton<FakeJobPublicationEventRepository>();
                collection.AddScoped<IJobPublicationEventRepository>(sp => sp.GetRequiredService<FakeJobPublicationEventRepository>());
                collection.AddSingleton<FakeJobModerationReviewRepository>();
                collection.AddScoped<IJobModerationReviewRepository>(sp => sp.GetRequiredService<FakeJobModerationReviewRepository>());
                collection.AddSingleton<FakeEntitlementEvaluatorRepository>();
                collection.AddScoped<IEntitlementEvaluatorRepository>(sp => sp.GetRequiredService<FakeEntitlementEvaluatorRepository>());
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, Guid.Parse("00000000-0000-0000-0000-000000000002"), "Employer");
    }

    // ── Fake repositories ──────────────────────────────────

    private sealed class FakeOrganisationRepository : IOrganisationRepository
    {
        private readonly Dictionary<Guid, Organisation> _orgs = new();

        public FakeOrganisationRepository()
        {
            var org = Organisation.Create(legalName: "Test Org", tradeName: "Test", sector: EmployerSector.Private, employeeBand: "1-10", organisationType: "Private Limited", nic2025Code: "0001");
            // Fix Id to a known value
            typeof(Organisation).GetProperty("Id")?.SetValue(org, Guid.Parse("00000000-0000-0000-0000-000000000001"));
            _orgs[org.Id] = org;
        }

        public Task AddAsync(Organisation organisation, CancellationToken cancellationToken = default)
        {
            _orgs[organisation.Id] = organisation;
            return Task.CompletedTask;
        }

        public Task<Organisation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _orgs.TryGetValue(id, out var org);
            return Task.FromResult(org);
        }

        public Task<IReadOnlyList<Organisation>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
        {
            var result = ids.Where(_orgs.ContainsKey).Select(id => _orgs[id]).ToList();
            return Task.FromResult<IReadOnlyList<Organisation>>(result);
        }

        public Task<IReadOnlyList<Organisation>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Organisation>>(_orgs.Values.ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        // ponytail: return true for all tests; replace with proper implementation when membership is needed in these tests
        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(true);
        }
    }

    private sealed class FakeOrganisationMembershipRepository : IOrganisationMembershipRepository
    {
        private readonly List<OrganisationMembership> _memberships = new();

        public FakeOrganisationMembershipRepository()
        {
            var membership = OrganisationMembership.Create(
                organisationId: Guid.Parse("00000000-0000-0000-0000-000000000001"),
                userAccountId: Guid.Parse("00000000-0000-0000-0000-000000000002"),
                role: OrganisationRole.Recruiter);
            _memberships.Add(membership);
        }

        public Task AddAsync(OrganisationMembership membership, CancellationToken cancellationToken = default)
        {
            _memberships.Add(membership);
            return Task.CompletedTask;
        }

        public Task<OrganisationMembership?> GetAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
        {
            var m = _memberships.FirstOrDefault(x => x.OrganisationId == organisationId && x.UserAccountId == userAccountId);
            return Task.FromResult(m);
        }

        public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<OrganisationMembership>>(_memberships.Where(x => x.UserAccountId == userAccountId).ToList());
        }

        public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<OrganisationMembership>>(_memberships.Where(x => x.OrganisationId == organisationId).ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobPostingRepository : IJobPostingRepository
    {
        private readonly Dictionary<Guid, JobPosting> _postings = new();

        public FakeJobPostingRepository()
        {
            var orgId = Guid.Parse("00000000-0000-0000-0000-000000000001");

            // A submitted job posting (editable, ready for publish)
            var draftId = Guid.Parse("00000000-0000-0000-0000-000000000001");
            var draft = JobPosting.Create(
                organisationId: orgId,
                title: "Existing Draft",
                description: "Existing description",
                engagementMode: EngagementMode.FullTime,
                vacancyCount: 1,
                urgency: Urgency.Normal,
                expiresAt: null);
            draft.Submit();
            typeof(JobPosting).GetProperty("Id")!.SetValue(draft, draftId);
            _postings[draftId] = draft;

            // A published job posting (not editable)
            var publishedId = Guid.Parse("00000000-0000-0000-0000-000000000010");
            var published = JobPosting.Create(
                organisationId: orgId,
                title: "Published Job",
                description: "Published description",
                engagementMode: EngagementMode.FullTime,
                vacancyCount: 1,
                urgency: Urgency.Normal,
                expiresAt: null);
            typeof(JobPosting).GetProperty("Status")?.SetValue(published, DraftStatus.Published);
            typeof(JobPosting).GetProperty("Id")!.SetValue(published, publishedId);
            _postings[publishedId] = published;
        }

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _postings[jobPosting.Id] = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_postings.GetValueOrDefault(id));

        public Task<IReadOnlyList<JobPosting>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<JobPosting>>(_postings.Values.ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeDraftLocationStore : IJobDraftLocationStore
    {
        public Task<T> WithOrganisationLockAsync<T>(Guid organisationId, Func<Task<T>> action,
            CancellationToken cancellationToken) => action();
        public Task<bool> AreAuthoringGeographiesAsync(IReadOnlyList<Guid> geographyIds, CancellationToken cancellationToken)
            => Task.FromResult(geographyIds.All(id => id == DraftLocalityId || id == DraftCityId));
        public Task LoadLocationsAsync(JobPosting job, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task AddAsync(JobLocation location, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeJobPostingRoleRepository : IJobPostingRoleRepository
    {
        private readonly Dictionary<Guid, JobPostingRole> _roles = new();

        public Task AddAsync(JobPostingRole role, CancellationToken cancellationToken = default)
        {
            _roles[role.JobPostingId] = role;
            return Task.CompletedTask;
        }

        public Task<JobPostingRole?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            _roles.TryGetValue(jobPostingId, out var role);
            return Task.FromResult(role);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeTaxonomyLookupRepository : ITaxonomyLookupRepository
    {
        public Task<IReadOnlyList<Role>> GetRolesAsync(long? jobFamilyId, long? taxonomyVersionId, string? search, bool? isActive, CancellationToken cancellationToken = default)
        {
            var id = taxonomyVersionId ?? 1;
            var role = Role.Create(canonicalName: "Software Engineer", slug: "software-engineer", jobFamilyId: 1, taxonomyVersionId: 1, isActive: true);
            typeof(Role).GetProperty("Id")?.SetValue(role, id);
            return Task.FromResult<IReadOnlyList<Role>>(new List<Role> { role });
        }

        public Task<IReadOnlyList<Specialisation>> GetSpecialisationsAsync(long? roleId, string? search, bool? isActive, CancellationToken cancellationToken = default)
        {
            var spec = Specialisation.Create(roleId ?? 1, "Backend", "BACKEND");
            typeof(Specialisation).GetProperty("Id")?.SetValue(spec, 2);
            return Task.FromResult<IReadOnlyList<Specialisation>>(new List<Specialisation> { spec });
        }

        public Task<IReadOnlyList<WorkContext>> GetWorkContextsAsync(long? roleId, string? search, bool? isActive, CancellationToken cancellationToken = default)
        {
            var wc = WorkContext.Create(roleId ?? 1, "ONSITE", "On-site");
            typeof(WorkContext).GetProperty("Id")?.SetValue(wc, 3);
            return Task.FromResult<IReadOnlyList<WorkContext>>(new List<WorkContext> { wc });
        }

        public Task<IReadOnlyList<TaxonomyVersion>> GetTaxonomyVersionsAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<TaxonomyVersion>>(new List<TaxonomyVersion>());
        }

        public Task<IReadOnlyList<JobFamily>> GetJobFamiliesAsync(long? taxonomyVersionId = null, string? search = null, bool? isActive = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<JobFamily>>(new List<JobFamily>());
        }

        public Task<IReadOnlyList<Skill>> GetSkillsAsync(long? taxonomyVersionId = null, string? search = null, bool? isActive = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Skill>>(new List<Skill>());
        }

        public Task<IReadOnlyList<Geography>> GetGeographiesAsync(GeographyType? type = null, string? search = null, bool? hasCoordinates = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<Geography>>(new List<Geography>());
        }
    }

    private sealed class FakeRoleTemplateTaxonomyReader : IRoleTemplateTaxonomyReader
    {
        public Task<RoleTemplateTaxonomyMatch?> FindActiveAsync(long roleId, long? specialisationId, long? workContextId,
            CancellationToken cancellationToken)
            => Task.FromResult<RoleTemplateTaxonomyMatch?>(roleId == 1
                ? new(specialisationId is null or 2, workContextId is null or 3)
                : null);
    }

    private static StringContent CreateJsonContent(object obj) =>
        new(JsonSerializer.Serialize(obj), System.Text.Encoding.UTF8, "application/json");

    private static JsonElement GetData(JsonElement response) => response.GetProperty("data");

    private static JsonElement? GetErrors(JsonElement response)
    {
        if (response.TryGetProperty("errors", out var errors))
        {
            return errors;
        }
        return null;
    }

    // ── RoleTemplateDefaultRequirements query ─────────────────────────

    [Fact]
    public async Task RoleTemplateDefaultRequirements_without_approved_template_returns_no_requirements()
    {
        // Act
        var query = new { query = @"{ roleTemplateDefaultRequirements(roleId: 1) { isSuccess roleId errorCode defaultRequirements { requirementType value level gate question } } }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("roleTemplateDefaultRequirements");
        Assert.False(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal(1, data.GetProperty("roleId").GetInt64());
        Assert.Equal("ROLE_TEMPLATE_NOT_CONFIGURED", data.GetProperty("errorCode").GetString());
        Assert.Equal(0, data.GetProperty("defaultRequirements").GetArrayLength());
    }

    [Fact]
    public async Task RoleTemplateDefaultRequirements_rejects_an_unknown_specialisation()
    {
        // Act
        var query = new { query = @"{ roleTemplateDefaultRequirements(roleId: 1, specialisationId: 9999) { isSuccess errorCode defaultRequirements { requirementType value level } } }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("roleTemplateDefaultRequirements");
        Assert.False(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("SPECIALISATION_NOT_FOUND", data.GetProperty("errorCode").GetString());
        Assert.Equal(0, data.GetProperty("defaultRequirements").GetArrayLength());
    }

    [Fact]
    public async Task RoleTemplateDefaultRequirements_invalid_roleId_returns_validation_failed()
    {
        // Act
        var query = new { query = @"{ roleTemplateDefaultRequirements(roleId: 0) { isSuccess errorCode errorMessage } }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode(); // GraphQL returns 200 even for errors
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.True(content.TryGetProperty("errors", out _));
        var errors = content.GetProperty("errors");
        Assert.True(errors.GetArrayLength() > 0);
        Assert.Equal("VALIDATION_FAILED", errors[0].GetProperty("extensions").GetProperty("code").GetString());
    }

    [Fact]
    public async Task RoleTemplateDefaultRequirements_does_not_invent_a_gate_for_a_valid_work_context()
    {
        // Act
        var query = new { query = @"{ roleTemplateDefaultRequirements(roleId: 1, specialisationId: 2, workContextId: 3) { isSuccess errorCode defaultRequirements { requirementType value gate } } }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("roleTemplateDefaultRequirements");
        Assert.False(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("ROLE_TEMPLATE_NOT_CONFIGURED", data.GetProperty("errorCode").GetString());
        Assert.Equal(0, data.GetProperty("defaultRequirements").GetArrayLength());
    }

    // ── CreateJobDraft mutation ────────────────────────────────────────

    [Fact]
    public async Task DraftLocations_CanBeCreatedResumedPatchedAndClearedByTheirOrganisation()
    {
        var organisationId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var callerUserAccountId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        const string create = """
            mutation Create($input: CreateJobDraftInput!) {
                createJobDraft(input: $input) { isSuccess jobPostingId errorCode }
            }
            """;
        const string update = """
            mutation Update($input: UpdateJobDraftInput!) {
                updateJobDraft(input: $input) { isSuccess errorCode }
            }
            """;
        const string details = """
            query Details($jobId: UUID!, $organisationId: UUID!) {
                jobPublicationDetails(jobPostingId: $jobId, organisationId: $organisationId) {
                    locations { geographyId candidateRadiusKm isPrimary }
                }
            }
            """;
        var result = await SendAsync(create, new
        {
            input = new
            {
                organisationId, callerUserAccountId, title = "Driver", description = "Local work",
                engagementMode = "FullTime", roleId = 1,
                locations = new[]
                {
                    new { geographyId = DraftLocalityId, candidateRadiusKm = (decimal?)12.25m },
                    new { geographyId = DraftCityId, candidateRadiusKm = (decimal?)null },
                },
            },
        }, "createJobDraft");
        Assert.True(result.GetProperty("isSuccess").GetBoolean());
        var jobPostingId = result.GetProperty("jobPostingId").GetGuid();
        var locations = await ReadLocationsAsync();
        Assert.Equal(2, locations.GetArrayLength());
        Assert.Equal(DraftLocalityId, locations[0].GetProperty("geographyId").GetGuid());
        Assert.True(locations[0].GetProperty("isPrimary").GetBoolean());
        Assert.Equal(12.25m, locations[0].GetProperty("candidateRadiusKm").GetDecimal());

        using var outsider = _factory.CreateClient();
        outsider.SignIn(_factory, Guid.NewGuid(), "Employer");
        using var denied = await outsider.PostAsJsonAsync("/graphql", new
        {
            query = details,
            variables = new { jobId = jobPostingId, organisationId },
        });
        denied.EnsureSuccessStatusCode();
        TestGraphQL.AssertError(await denied.Content.ReadFromJsonAsync<JsonElement>(), "FORBIDDEN");

        await AssertUpdatedAsync(new { jobPostingId, organisationId, callerUserAccountId, title = "Driver updated" });
        Assert.Equal(2, (await ReadLocationsAsync()).GetArrayLength());

        var invalid = await SendAsync(update, new
        {
            input = new
            {
                jobPostingId, organisationId, callerUserAccountId,
                locations = new[] { new { geographyId = Guid.NewGuid() } },
            },
        }, "updateJobDraft");
        Assert.False(invalid.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("VALIDATION_FAILED", invalid.GetProperty("errorCode").GetString());
        Assert.Equal(2, (await ReadLocationsAsync()).GetArrayLength());

        await AssertUpdatedAsync(new
        {
            jobPostingId, organisationId, callerUserAccountId,
            locations = new[] { new { geographyId = DraftCityId, candidateRadiusKm = 5m } },
        });
        var replaced = Assert.Single((await ReadLocationsAsync()).EnumerateArray());
        Assert.Equal(DraftCityId, replaced.GetProperty("geographyId").GetGuid());
        Assert.True(replaced.GetProperty("isPrimary").GetBoolean());
        Assert.Equal(5m, replaced.GetProperty("candidateRadiusKm").GetDecimal());

        await AssertUpdatedAsync(new { jobPostingId, organisationId, callerUserAccountId, locations = Array.Empty<object>() });
        Assert.Equal(0, (await ReadLocationsAsync()).GetArrayLength());

        async Task AssertUpdatedAsync(object input)
        {
            var updated = await SendAsync(update, new { input }, "updateJobDraft");
            Assert.True(updated.GetProperty("isSuccess").GetBoolean());
        }

        async Task<JsonElement> ReadLocationsAsync()
            => (await SendAsync(details, new { jobId = jobPostingId, organisationId }, "jobPublicationDetails"))
                .GetProperty("locations");

        async Task<JsonElement> SendAsync(string query, object variables, string field)
        {
            using var response = await _client.PostAsJsonAsync("/graphql", new { query, variables });
            response.EnsureSuccessStatusCode();
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Null(GetErrors(body));
            return GetData(body).GetProperty(field);
        }
    }

    [Fact]
    public async Task CreateJobDraft_happy_path_returns_draft()
    {
        // Act
        var query = new { query = @"mutation {
            createJobDraft(input: {
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002"",
                title: ""Test Draft Job"",
                description: ""A test job description"",
                engagementMode: ""FullTime"",
                roleId: 1,
                vacancyCount: 3,
                urgency: ""Normal""
            }) {
                isSuccess jobPostingId title status organisationId errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("createJobDraft");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        Assert.NotEqual(Guid.Empty, Guid.Parse(data.GetProperty("jobPostingId").GetString()!));
        Assert.Equal("Test Draft Job", data.GetProperty("title").GetString());
        Assert.Equal("Draft", data.GetProperty("status").GetString());
        Assert.Null(data.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task CreateJobDraft_empty_title_returns_validation_failed()
    {
        // Act
        var query = new { query = @"mutation {
            createJobDraft(input: {
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002"",
                title: """",
                description: ""Description"",
                engagementMode: ""FullTime"",
                roleId: 1
            }) {
                isSuccess errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("createJobDraft");
        Assert.False(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("VALIDATION_FAILED", data.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task CreateJobDraft_missing_membership_returns_forbidden()
    {
        // Act — non-member organisation user
        var query = new { query = @"mutation {
            createJobDraft(input: {
                organisationId: ""00000000-0000-0000-0000-000000000099"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000098"",
                title: ""Unauthorised Draft"",
                description: ""Description"",
                engagementMode: ""FullTime"",
                roleId: 1
            }) {
                isSuccess errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        TestGraphQL.AssertError(content, "FORBIDDEN");
    }

    [Fact]
    public async Task UpdateJobDraft_happy_path_returns_updated_draft()
    {
        var query = new { query = @"mutation {
            updateJobDraft(input: {
                jobPostingId: ""00000000-0000-0000-0000-000000000001"",
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002"",
                title: ""Updated Draft Title""
            }) {
                isSuccess jobPostingId title status errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("updateJobDraft");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Updated Draft Title", data.GetProperty("title").GetString());
    }

    [Fact]
    public async Task UpdateJobDraft_empty_jobPostingId_returns_validation_failed()
    {
        // Act
        var query = new { query = @"mutation {
            updateJobDraft(input: {
                jobPostingId: ""00000000-0000-0000-0000-000000000000"",
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002"",
                title: ""Updated""
            }) {
                isSuccess errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("updateJobDraft");
        Assert.False(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("VALIDATION_FAILED", data.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task UpdateJobDraft_non_editable_status_returns_not_editable()
    {
        // Act — try updating a published job
        var query = new { query = @"mutation {
            updateJobDraft(input: {
                jobPostingId: ""00000000-0000-0000-0000-000000000010"",
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002"",
                title: ""Can't Update""
            }) {
                isSuccess errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("updateJobDraft");
        Assert.False(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("JOB_POSTING_NOT_EDITABLE", data.GetProperty("errorCode").GetString());
    }

    // ── PublishJob mutation ────────────────────────────────────────

    [Fact]
    public async Task PublishJob_happy_path_returns_published()
    {
        // Act
        var query = new { query = @"mutation {
            publishJob(input: {
                jobPostingId: ""00000000-0000-0000-0000-000000000001"",
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002""
            }) {
                isSuccess jobPostingId status eventType errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("publishJob");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Published", data.GetProperty("status").GetString());
        Assert.Equal("Publish", data.GetProperty("eventType").GetString());
        Assert.Null(data.GetProperty("errorCode").GetString());
    }

    [Fact]
    public async Task PublishJob_non_member_returns_forbidden()
    {
        // Act
        var query = new { query = @"mutation {
            publishJob(input: {
                jobPostingId: ""00000000-0000-0000-0000-000000000001"",
                organisationId: ""00000000-0000-0000-0000-000000000099"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000098""
            }) {
                isSuccess errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        TestGraphQL.AssertError(content, "FORBIDDEN");
    }

    [Fact]
    public async Task PauseJob_happy_path_returns_paused()
    {
        // Act
        var query = new { query = @"mutation {
            pauseJob(input: {
                jobPostingId: ""00000000-0000-0000-0000-000000000010"",
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002""
            }) {
                isSuccess jobPostingId status eventType errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("pauseJob");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Pause", data.GetProperty("eventType").GetString());
    }

    // ── ResumeJob mutation ────────────────────────────────────────

    [Fact]
    public async Task ResumeJob_happy_path_returns_resumed()
    {
        var pause = new { query = @"mutation { pauseJob(input: { jobPostingId: ""00000000-0000-0000-0000-000000000010"", organisationId: ""00000000-0000-0000-0000-000000000001"", callerUserAccountId: ""00000000-0000-0000-0000-000000000002"" }) { isSuccess } }" };
        var paused = await _client.PostAsJsonAsync("/graphql", pause);
        var pausedBody = await paused.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(pausedBody.GetProperty("data").GetProperty("pauseJob").GetProperty("isSuccess").GetBoolean());
        // Act
        var query = new { query = @"mutation {
            resumeJob(input: {
                jobPostingId: ""00000000-0000-0000-0000-000000000010"",
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002""
            }) {
                isSuccess jobPostingId status eventType errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("resumeJob");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Resume", data.GetProperty("eventType").GetString());
    }

    // ── Driver job authoring & full lifecycle flow (IW8-114) ─────────

    [Fact]
    public async Task Driver_job_full_lifecycle_draft_publish_pause_resume_close()
    {
        var orgId = "00000000-0000-0000-0000-000000000001";
        var callerId = "00000000-0000-0000-0000-000000000002";

        // 1. Create full Driver job draft
        var createMutation = new
        {
            query = @"mutation {
                createJobDraft(input: {
                    organisationId: """ + orgId + @""",
                    callerUserAccountId: """ + callerId + @""",
                    title: ""Heavy Commercial Vehicle Driver"",
                    description: ""Experienced commercial truck driver for long-haul interstate logistics routes."",
                    engagementMode: ""FullTime"",
                    roleId: 1,
                    specialisationId: 2,
                    workContextId: 3,
                    vacancyCount: 4,
                    urgency: ""Immediate""
                }) {
                    isSuccess jobPostingId title status errorCode errorMessage
                }
            }"
        };
        var createResponse = await _client.PostAsJsonAsync("/graphql", createMutation);
        createResponse.EnsureSuccessStatusCode();
        var createContent = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Null(GetErrors(createContent));
        var createData = GetData(createContent).GetProperty("createJobDraft");
        Assert.True(createData.GetProperty("isSuccess").GetBoolean());
        var jobPostingId = createData.GetProperty("jobPostingId").GetString();
        Assert.NotNull(jobPostingId);

        // 2. Publish Driver job
        var publishMutation = new
        {
            query = @"mutation {
                publishJob(input: {
                    jobPostingId: """ + jobPostingId + @""",
                    organisationId: """ + orgId + @""",
                    callerUserAccountId: """ + callerId + @"""
                }) {
                    isSuccess jobPostingId status eventType errorCode errorMessage
                }
            }"
        };
        var publishResponse = await _client.PostAsJsonAsync("/graphql", publishMutation);
        publishResponse.EnsureSuccessStatusCode();
        var publishContent = await publishResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Null(GetErrors(publishContent));
        var publishData = GetData(publishContent).GetProperty("publishJob");
        Assert.True(publishData.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Published", publishData.GetProperty("status").GetString());

        // 3. Pause Driver job
        var pauseMutation = new
        {
            query = @"mutation {
                pauseJob(input: {
                    jobPostingId: """ + jobPostingId + @""",
                    organisationId: """ + orgId + @""",
                    callerUserAccountId: """ + callerId + @"""
                }) {
                    isSuccess jobPostingId status eventType errorCode errorMessage
                }
            }"
        };
        var pauseResponse = await _client.PostAsJsonAsync("/graphql", pauseMutation);
        pauseResponse.EnsureSuccessStatusCode();
        var pauseContent = await pauseResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Null(GetErrors(pauseContent));
        var pauseData = GetData(pauseContent).GetProperty("pauseJob");
        Assert.True(pauseData.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Pause", pauseData.GetProperty("eventType").GetString());

        // 4. Resume Driver job
        var resumeMutation = new
        {
            query = @"mutation {
                resumeJob(input: {
                    jobPostingId: """ + jobPostingId + @""",
                    organisationId: """ + orgId + @""",
                    callerUserAccountId: """ + callerId + @"""
                }) {
                    isSuccess jobPostingId status eventType errorCode errorMessage
                }
            }"
        };
        var resumeResponse = await _client.PostAsJsonAsync("/graphql", resumeMutation);
        resumeResponse.EnsureSuccessStatusCode();
        var resumeContent = await resumeResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Null(GetErrors(resumeContent));
        var resumeData = GetData(resumeContent).GetProperty("resumeJob");
        Assert.True(resumeData.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Published", resumeData.GetProperty("status").GetString());

        // 5. Close Driver job
        var closeMutation = new
        {
            query = @"mutation {
                closeJob(input: {
                    jobPostingId: """ + jobPostingId + @""",
                    organisationId: """ + orgId + @""",
                    callerUserAccountId: """ + callerId + @"""
                }) {
                    isSuccess jobPostingId status eventType errorCode errorMessage
                }
            }"
        };
        var closeResponse = await _client.PostAsJsonAsync("/graphql", closeMutation);
        closeResponse.EnsureSuccessStatusCode();
        var closeContent = await closeResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Null(GetErrors(closeContent));
        var closeData = GetData(closeContent).GetProperty("closeJob");
        Assert.True(closeData.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Closed", closeData.GetProperty("status").GetString());
    }

    // ── CloseJob mutation ────────────────────────────────────────

    [Fact]
    public async Task CloseJob_happy_path_returns_closed()
    {
        // Act
        var query = new { query = @"mutation {
            closeJob(input: {
                jobPostingId: ""00000000-0000-0000-0000-000000000010"",
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002""
            }) {
                isSuccess jobPostingId status eventType errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("closeJob");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Closed", data.GetProperty("status").GetString());
        Assert.Equal("Close", data.GetProperty("eventType").GetString());
    }

    // ── MarkFilled mutation ────────────────────────────────────────

    [Fact]
    public async Task MarkFilled_happy_path_returns_filled()
    {
        // Act
        var query = new { query = @"mutation {
            markFilled(input: {
                jobPostingId: ""00000000-0000-0000-0000-000000000010"",
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002""
            }) {
                isSuccess jobPostingId status eventType errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("markFilled");
        Assert.True(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("Fill", data.GetProperty("eventType").GetString());
    }

    [Fact]
    public async Task MarkFilled_non_published_returns_invalid_state_transition()
    {
        // Act — try to mark a draft job as filled
        var query = new { query = @"mutation {
            markFilled(input: {
                jobPostingId: ""00000000-0000-0000-0000-000000000001"",
                organisationId: ""00000000-0000-0000-0000-000000000001"",
                callerUserAccountId: ""00000000-0000-0000-0000-000000000002""
            }) {
                isSuccess errorCode errorMessage
            }
        }" };
        var response = await _client.PostAsJsonAsync("/graphql", query);
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Assert
        Assert.Null(GetErrors(content));
        var data = GetData(content).GetProperty("markFilled");
        Assert.False(data.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("INVALID_STATE_TRANSITION", data.GetProperty("errorCode").GetString());
    }

    // ── Fake repositories for JobLifecycleService dependencies ─────

    private sealed class FakeJobLocationRepository : IJobLocationRepository
    {
        private readonly List<JobLocation> _locations = new();

        public FakeJobLocationRepository()
        {
            var orgId = Guid.Parse("00000000-0000-0000-0000-000000000001");
            var jobPostingId = Guid.Parse("00000000-0000-0000-0000-000000000001");
            _locations.Add(JobLocation.Create(jobPostingId, geographyId: null, addressLine1: "123 Main St", isPrimary: true));
        }

        public Task AddAsync(JobLocation jobLocation, CancellationToken cancellationToken = default)
        {
            _locations.Add(jobLocation);
            return Task.CompletedTask;
        }

        public Task<JobLocation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_locations.FirstOrDefault(l => l.Id == id));
        }

        public Task<IReadOnlyList<JobLocation>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            var existing = _locations.Where(l => l.JobPostingId == jobPostingId).ToList();
            if (existing.Count > 0)
            {
                return Task.FromResult<IReadOnlyList<JobLocation>>(existing);
            }
            // Provide a primary location default for any created job
            var defaultLoc = JobLocation.Create(jobPostingId, geographyId: null, addressLine1: "100 Transport Hub, Sector 18", isPrimary: true);
            _locations.Add(defaultLoc);
            return Task.FromResult<IReadOnlyList<JobLocation>>(new List<JobLocation> { defaultLoc });
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeCompensationPackageRepository : ICompensationPackageRepository
    {
        public Task AddAsync(CompensationPackage compensation, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<CompensationPackage?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
            => Task.FromResult<CompensationPackage?>(null);
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobSkillRequirementRepository : IJobSkillRequirementRepository
    {
        public Task AddAsync(JobSkillRequirement requirement, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<JobSkillRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<JobSkillRequirement>>(new List<JobSkillRequirement>());
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobLanguageRequirementRepository : IJobLanguageRequirementRepository
    {
        public Task AddAsync(JobLanguageRequirement requirement, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<JobLanguageRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<JobLanguageRequirement>>(new List<JobLanguageRequirement>());
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobExperienceRequirementRepository : IJobExperienceRequirementRepository
    {
        public Task AddAsync(JobExperienceRequirement requirement, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<JobExperienceRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<JobExperienceRequirement>>(new List<JobExperienceRequirement>());
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobCredentialRequirementRepository : IJobCredentialRequirementRepository
    {
        public Task AddAsync(JobCredentialRequirement requirement, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<JobCredentialRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<JobCredentialRequirement>>(new List<JobCredentialRequirement>());
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobEducationRequirementRepository : IJobEducationRequirementRepository
    {
        public Task AddAsync(JobEducationRequirement requirement, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<JobEducationRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<JobEducationRequirement>>(new List<JobEducationRequirement>());
        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobPublicationEventRepository : IJobPublicationEventRepository
    {
        private readonly List<JobPublicationEvent> _events = new();

        public Task AddAsync(JobPublicationEvent @event, CancellationToken cancellationToken = default)
        {
            _events.Add(@event);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<JobPublicationEvent>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<JobPublicationEvent>>(_events.Where(e => e.JobPostingId == jobPostingId).ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeJobModerationReviewRepository : IJobModerationReviewRepository
    {
        private readonly List<JobModerationReview> _reviews = new();

        public Task AddAsync(JobModerationReview review, CancellationToken cancellationToken = default)
        {
            _reviews.Add(review);
            return Task.CompletedTask;
        }

        public Task<JobModerationReview?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<JobModerationReview?>(_reviews.FirstOrDefault(r => r.JobPostingId == jobPostingId));
        }

        public Task<IReadOnlyList<JobModerationReview>> GetPendingReviewsAsync(int first = 20, string? after = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<JobModerationReview>>(_reviews.Where(r => r.Status == ModerationStatus.Pending).ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeEntitlementEvaluatorRepository : IEntitlementEvaluatorRepository
    {
        private readonly OrganisationSubscription _subscription;
        private readonly PlanEntitlement _planEntitlement;
        private readonly EntitlementDefinition _jobSlotsDefinition;

        public FakeEntitlementEvaluatorRepository()
        {
            var orgId = Guid.Parse("00000000-0000-0000-0000-000000000001");
            var planVersionId = Guid.Parse("00000000-0000-0000-0000-0000000000ff");
            var planVersion = SubscriptionPlanVersion.Create(
                Guid.Parse("00000000-0000-0000-0000-0000000000aa"),
                BillingInterval.Monthly, "INR");
            typeof(SubscriptionPlanVersion).GetProperty("Id")?.SetValue(planVersion, planVersionId);
            _subscription = OrganisationSubscription.Create(
                orgId, planVersionId,
                DateTime.UtcNow.AddDays(-15), DateTime.UtcNow.AddDays(15));
            _subscription.UpdateStatus(SubscriptionStatus.Active);
            _jobSlotsDefinition = EntitlementDefinition.Create(
                "JOB_SLOTS", "Job Slots", EntitlementUnit.Count, ResetCadence.Monthly);
            _planEntitlement = PlanEntitlement.Create(planVersion, _jobSlotsDefinition, enabled: true, limit: 10m);
        }

        public Task<OrganisationSubscription?> GetActiveSubscriptionAsync(Guid organisationId, CancellationToken cancellationToken = default)
            => Task.FromResult<OrganisationSubscription?>(organisationId == Guid.Parse("00000000-0000-0000-0000-000000000001") ? _subscription : null);

        public Task<PlanEntitlement?> GetPlanEntitlementAsync(Guid planVersionId, string entitlementDefinitionCode, CancellationToken cancellationToken = default)
            => Task.FromResult<PlanEntitlement?>(
                planVersionId == Guid.Parse("00000000-0000-0000-0000-0000000000ff") && entitlementDefinitionCode == "JOB_SLOTS"
                    ? _planEntitlement : null);

        public Task<EntitlementDefinition?> GetEntitlementDefinitionAsync(string code, CancellationToken cancellationToken = default)
            => Task.FromResult<EntitlementDefinition?>(code == "JOB_SLOTS" ? _jobSlotsDefinition : null);

        public Task<decimal> GetUsageAsync(Guid organisationId, string entitlementDefinitionCode, DateTime windowStart, DateTime windowEnd, CancellationToken cancellationToken = default)
            => Task.FromResult(0m);
    }
}
