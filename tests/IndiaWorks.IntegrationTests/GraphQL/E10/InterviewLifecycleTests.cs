using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.IntegrationTests.GraphQL.E10;

public sealed class InterviewLifecycleTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task EmployerCanScheduleRescheduleCompleteAndCancelThroughGraphQL()
    {
        var employer = UserAccount.Create("Fixture hiring manager");
        var candidate = UserAccount.Create("Fixture applicant");
        var profile = CandidateProfile.Create(candidate.Id);
        var organisation = Organisation.Create("Fixture interview employer");
        var otherOrganisation = Organisation.Create("Fixture other employer");
        var job = JobPosting.Create(organisation.Id, "Fixture role", "Fixture description", EngagementMode.FullTime);
        var application = CandidateApplication.Create(profile.Id, job.Id);
        await using (var seed = Context())
        {
            await seed.Database.MigrateAsync();
            seed.AddRange(employer, candidate, profile, organisation, otherOrganisation, job, application,
                OrganisationMembership.Create(organisation.Id, employer.Id, OrganisationRole.Recruiter),
                OrganisationMembership.Create(otherOrganisation.Id, employer.Id, OrganisationRole.Recruiter));
            await seed.SaveChangesAsync();
        }

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString }));
            builder.ConfigureServices(services => services.AddScoped(_ => Context()));
        });
        using var client = factory.CreateClient();
        client.SignIn(factory, employer.Id);
        var startAt = new DateTime(2030, 10, 21, 10, 0, 0, DateTimeKind.Utc);
        var schedule = new
        {
            organisationId = organisation.Id,
            applicationId = application.Id,
            startAt,
            endAt = startAt.AddHours(1),
            interviewType = "VIDEO",
            timezone = "Asia/Kolkata"
        };

        var wrongTenant = await MutationAsync(client, "scheduleInterview", "ScheduleInterviewInput",
            schedule with { organisationId = otherOrganisation.Id });
        Assert.Equal("FORBIDDEN", wrongTenant.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString());

        var first = Result(await MutationAsync(client, "scheduleInterview", "ScheduleInterviewInput", schedule),
            "scheduleInterview");
        var firstId = first.GetProperty("id").GetGuid();
        Assert.Equal(InterviewStatus.Scheduled, first.GetProperty("status").GetString());

        var reschedule = Result(await MutationAsync(client, "rescheduleInterview", "RescheduleInterviewInput", new
        {
            organisationId = organisation.Id,
            interviewId = firstId,
            startAt = startAt.AddHours(2),
            endAt = startAt.AddHours(3),
            timezone = "Asia/Kolkata"
        }), "rescheduleInterview");
        Assert.Equal(InterviewStatus.Rescheduled, reschedule.GetProperty("status").GetString());

        var completion = Result(await MutationAsync(client, "completeInterview", "CompleteInterviewInput", new
        {
            organisationId = organisation.Id,
            interviewId = firstId,
            outcome = "PASSED"
        }), "completeInterview");
        Assert.Equal(InterviewStatus.Completed, completion.GetProperty("status").GetString());

        var second = Result(await MutationAsync(client, "scheduleInterview", "ScheduleInterviewInput",
            schedule with { startAt = startAt.AddDays(1), endAt = startAt.AddDays(1).AddHours(1) }), "scheduleInterview");
        var secondId = second.GetProperty("id").GetGuid();
        var cancellation = Result(await MutationAsync(client, "cancelInterview", "CancelInterviewInput", new
        {
            organisationId = organisation.Id,
            interviewId = secondId,
            reason = "Fixture cancellation"
        }), "cancelInterview");
        Assert.Equal(InterviewStatus.Cancelled, cancellation.GetProperty("status").GetString());

        var readBack = Result(await SendAsync(client, """
            query GetInterviews($organisationId: UUID!, $applicationId: UUID!) {
                interviews(organisationId: $organisationId, applicationId: $applicationId) {
                    id status outcome scheduledStartAt timezone
                }
            }
            """, new { organisationId = organisation.Id, applicationId = application.Id }), "interviews");
        Assert.Equal(2, readBack.GetArrayLength());
        var completed = Assert.Single(readBack.EnumerateArray(), row => row.GetProperty("id").GetGuid() == firstId);
        Assert.Equal(InterviewStatus.Completed, completed.GetProperty("status").GetString());
        Assert.Equal("PASSED", completed.GetProperty("outcome").GetString());
        Assert.Equal(startAt.AddHours(2), completed.GetProperty("scheduledStartAt").GetDateTime());
        Assert.Equal("Asia/Kolkata", completed.GetProperty("timezone").GetString());
        var cancelled = Assert.Single(readBack.EnumerateArray(), row => row.GetProperty("id").GetGuid() == secondId);
        Assert.Equal(InterviewStatus.Cancelled, cancelled.GetProperty("status").GetString());

        await using var saved = Context();
        Assert.Equal(2, await saved.Interviews.CountAsync());
        Assert.False(await saved.Interviews.AnyAsync(item => item.OrganisationId == otherOrganisation.Id));
    }

    private AppDbContext Context() => new(new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(database.ConnectionString).Options);

    private static Task<JsonElement> MutationAsync(HttpClient client, string field, string inputType, object input) =>
        SendAsync(client, $$"""
            mutation InterviewAction($input: {{inputType}}!) {
                {{field}}(input: $input) { id status }
            }
            """, new { input });

    private static async Task<JsonElement> SendAsync(HttpClient client, string query, object variables)
    {
        using var response = await client.PostAsJsonAsync("/graphql", new { query, variables });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static JsonElement Result(JsonElement response, string field)
    {
        if (response.TryGetProperty("errors", out var errors))
            Assert.Fail(errors.ToString());
        return response.GetProperty("data").GetProperty(field);
    }
}
