using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.IntegrationTests.GraphQL.E05;

public sealed class DraftRequirementGraphQLTests(SqlServerContainerFixture database)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task EmployerCanSavePatchAndReadRequirementsWithinOrganisation()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning));
            builder.ConfigureServices(services => services.AddScoped(_ => new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(database.ConnectionString).Options)));
        });
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var expectedServer = new SqlConnectionStringBuilder(database.ConnectionString).DataSource;
        var connection = context.Database.GetDbConnection();
        Assert.True(connection.DataSource == expectedServer && connection.Database == database.DatabaseName,
            "The GraphQL fixture must use the disposable SQL database.");
        await context.Database.MigrateAsync();

        var owner = UserAccount.Create("Draft requirements test owner");
        var outsider = UserAccount.Create("Draft requirements test outsider");
        var employer = Organisation.Create("Draft requirements test employer");
        var otherEmployer = Organisation.Create("Unrelated tests employer");
        var version = TaxonomyVersion.Create("99.0.95", DateTime.UtcNow, TaxonomyVersionStatus.Active);
        context.AddRange(owner, outsider, employer, otherEmployer, version,
            OrganisationMembership.Create(employer.Id, owner.Id, OrganisationRole.Owner),
            OrganisationMembership.Create(otherEmployer.Id, outsider.Id, OrganisationRole.Owner));
        await context.SaveChangesAsync();
        var family = JobFamily.Create("GRAPHQL-DRAFT", "Draft requirements jobs", version.Id);
        context.JobFamilies.Add(family);
        await context.SaveChangesAsync();
        var role = Role.Create("Test driver", "test-requirements-driver", family.Id, version.Id);
        var skill = Skill.Create("GRAPHQL-NAVIGATION", "Navigation", version.Id);
        var credential = CredentialType.Create("GRAPHQL-LICENCE", "Driving licence", version.Id);
        var asset = AssetType.Create("GRAPHQL-VEHICLE", "Vehicle", version.Id);
        context.AddRange(role, skill, credential, asset);
        await context.SaveChangesAsync();

        const string create = """
            mutation Create($input: CreateJobDraftInput!) {
              createJobDraft(input: $input) { isSuccess jobPostingId errorCode errorMessage }
            }
            """;
        const string update = """
            mutation Update($input: UpdateJobDraftInput!) {
              updateJobDraft(input: $input) { isSuccess title errorCode errorField }
            }
            """;
        const string read = """
            query Read($job: UUID!, $org: UUID!) {
              jobPublicationDetails(jobPostingId: $job, organisationId: $org) {
                requirements {
                  experience { policy minMonths maxMonths level gate }
                  education { educationLevelCode courseCode level gate }
                  languages { languageCode minProficiency level gate }
                  skills { skillId minProficiency minMonthsExperience level gate }
                  credentials { taxonomyId level gate }
                  assets { taxonomyId level gate }
                }
              }
            }
            """;
        using var client = factory.CreateClient();
        client.SignIn(factory, owner.Id, "Employer");
        var response = await SendAsync(client, create, new
        {
            input = new
            {
                organisationId = employer.Id,
                callerUserAccountId = owner.Id,
                title = "Driver",
                description = "Local assignments",
                engagementMode = "FullTime",
                roleId = role.Id,
                requirements = new
                {
                    experience = new { policy = "EXPERIENCED", minMonths = 12, maxMonths = 36 },
                    education = new[] { new { educationLevelCode = "secondary", courseCode = "general" } },
                    languages = new[] { new { languageCode = "mr", minProficiency = "fluent" } },
                    skills = new[] { new { skillId = skill.Id, minProficiency = "intermediate", minMonthsExperience = 6 } },
                    credentials = new[] { new { taxonomyId = credential.Id, gate = "BLOCK" } },
                    assets = new[] { new { taxonomyId = asset.Id, level = "OPTIONAL", gate = "NONE" } }
                }
            }
        });
        var created = Payload(response, "createJobDraft");
        Assert.True(created.GetProperty("isSuccess").GetBoolean(), created.GetProperty("errorMessage").GetString());
        var jobId = created.GetProperty("jobPostingId").GetGuid();

        var original = await ReadRequirementsAsync();
        var experience = original.GetProperty("experience");
        Assert.Equal("EXPERIENCED", experience.GetProperty("policy").GetString());
        Assert.Equal(12, experience.GetProperty("minMonths").GetInt32());
        Assert.Equal(36, experience.GetProperty("maxMonths").GetInt32());
        Assert.Equal("REQUIRED", experience.GetProperty("level").GetString());
        Assert.Equal("WARN", experience.GetProperty("gate").GetString());
        var education = Only(original, "education");
        Assert.Equal("SECONDARY", education.GetProperty("educationLevelCode").GetString());
        Assert.Equal("GENERAL", education.GetProperty("courseCode").GetString());
        var language = Only(original, "languages");
        Assert.Equal("MR", language.GetProperty("languageCode").GetString());
        Assert.Equal("FLUENT", language.GetProperty("minProficiency").GetString());
        var savedSkill = Only(original, "skills");
        Assert.Equal(skill.Id, savedSkill.GetProperty("skillId").GetInt64());
        Assert.Equal("INTERMEDIATE", savedSkill.GetProperty("minProficiency").GetString());
        Assert.Equal(6, savedSkill.GetProperty("minMonthsExperience").GetInt32());
        Assert.Equal(credential.Id, Only(original, "credentials").GetProperty("taxonomyId").GetInt64());
        Assert.Equal("BLOCK", Only(original, "credentials").GetProperty("gate").GetString());
        Assert.Equal(asset.Id, Only(original, "assets").GetProperty("taxonomyId").GetInt64());
        Assert.Equal("OPTIONAL", Only(original, "assets").GetProperty("level").GetString());

        var invalid = await PatchAsync(new { skills = new[] { new { skillId = long.MaxValue } } });
        Assert.False(invalid.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("VALIDATION_FAILED", invalid.GetProperty("errorCode").GetString());
        Assert.Equal("requirements", invalid.GetProperty("errorField").GetString());
        Assert.Equal("Driver", await context.JobPostings.Where(job => job.Id == jobId).Select(job => job.Title).SingleAsync());
        var softBlock = await PatchAsync(new { languages = new[] { new { languageCode = "mr", level = "PREFERRED", gate = "BLOCK" } } });
        Assert.False(softBlock.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("requirements.languages", softBlock.GetProperty("errorField").GetString());

        var legacy = Payload(await SendAsync(client, update, new
        {
            input = new { jobPostingId = jobId, organisationId = employer.Id, callerUserAccountId = owner.Id, title = "Driver updated" }
        }), "updateJobDraft");
        Assert.True(legacy.GetProperty("isSuccess").GetBoolean());
        Assert.Equal(original.GetRawText(), (await ReadRequirementsAsync()).GetRawText());

        var cleared = await PatchAsync(new { experience = new { policy = "ANY" }, languages = Array.Empty<object>() });
        Assert.True(cleared.GetProperty("isSuccess").GetBoolean());
        var after = await ReadRequirementsAsync();
        Assert.Equal(JsonValueKind.Null, after.GetProperty("experience").ValueKind);
        Assert.Empty(after.GetProperty("languages").EnumerateArray());
        foreach (var group in new[] { "education", "skills", "credentials", "assets" })
            Assert.Equal(original.GetProperty(group).GetRawText(), after.GetProperty(group).GetRawText());

        using var anonymous = factory.CreateClient();
        AssertDenied(await SendAsync(anonymous, read, new { job = jobId, org = employer.Id }), "UNAUTHENTICATED");
        using var otherClient = factory.CreateClient();
        otherClient.SignIn(factory, outsider.Id, "Employer");
        AssertDenied(await SendAsync(otherClient, read, new { job = jobId, org = employer.Id }), "FORBIDDEN");
        Assert.Equal(JsonValueKind.Null, Payload(await SendAsync(otherClient, read,
            new { job = jobId, org = otherEmployer.Id }), "jobPublicationDetails").ValueKind);
        AssertDenied(await SendAsync(otherClient, update, new
        {
            input = new { jobPostingId = jobId, organisationId = employer.Id, callerUserAccountId = outsider.Id, title = "Intruder edit" }
        }), "FORBIDDEN");

        async Task<JsonElement> PatchAsync(object requirements)
            => Payload(await SendAsync(client, update, new
            {
                input = new { jobPostingId = jobId, organisationId = employer.Id, callerUserAccountId = owner.Id, title = "Patch title", requirements }
            }), "updateJobDraft");

        async Task<JsonElement> ReadRequirementsAsync()
            => Payload(await SendAsync(client, read, new { job = jobId, org = employer.Id }), "jobPublicationDetails")
                .GetProperty("requirements");
    }

    private static async Task<JsonElement> SendAsync(HttpClient client, string query, object variables)
    {
        using var response = await client.PostAsJsonAsync("/graphql", new { query, variables });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static JsonElement Payload(JsonElement response, string field)
    {
        Assert.False(response.TryGetProperty("errors", out var errors), errors.ValueKind == JsonValueKind.Array
            ? errors.GetRawText()
            : "GraphQL errors were returned.");
        return response.GetProperty("data").GetProperty(field);
    }

    private static JsonElement Only(JsonElement response, string group)
        => Assert.Single(response.GetProperty(group).EnumerateArray());

    private static void AssertDenied(JsonElement response, string code)
    {
        var error = Assert.Single(response.GetProperty("errors").EnumerateArray());
        Assert.Equal(code, error.GetProperty("extensions").GetProperty("code").GetString());
    }
}
