using IndiaWorks.Api.Security;
using System.Text.Json;
using HotChocolate.AspNetCore;
using IndiaWorks.Api.GraphQL.E00;
using IndiaWorks.Api.GraphQL.E00.Types;
using IndiaWorks.Api.GraphQL.E01;
using IndiaWorks.Api.GraphQL.E01.Types;
using IndiaWorks.Api.GraphQL.E02;
using IndiaWorks.Api.GraphQL.E02.Types;
using IndiaWorks.Api.GraphQL.E03;
using IndiaWorks.Api.GraphQL.E03.Types;
using IndiaWorks.Api.GraphQL.E04;
using IndiaWorks.Api.GraphQL.E04.Types;
using GraphQLErrorFilter = IndiaWorks.Api.GraphQL.E04.Types.GraphQLErrorFilter;
using IndiaWorks.Api.GraphQL.E05;
using IndiaWorks.Api.GraphQL.E05.Types;
using CandidateQueries = IndiaWorks.Api.GraphQL.E06.ExposeQueries;
using CandidateMutations = IndiaWorks.Api.GraphQL.E06.ExposeMutations;
using IndiaWorks.Api.GraphQL.E07;
using IndiaWorks.Api.GraphQL.E07.Types;
using IndiaWorks.Api.Options;
using IndiaWorks.Api.Routing;
using IndiaWorks.Api.Rest.E01;
using IndiaWorks.Api.Rest.E04;
using IndiaWorks.Application;
using IndiaWorks.Contracts.Health;
using IndiaWorks.Domain;
using IndiaWorks.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.SingleLine = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
    options.UseUtcTimestamp = true;
});

builder.Services
    .AddOptions<IndiaWorksApiOptions>()
    .Bind(builder.Configuration.GetSection("IndiaWorks"))
    .ValidateDataAnnotations()
    .Validate(options => !string.IsNullOrWhiteSpace(options.ServiceName), "ServiceName is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.ArchitectureBaseline), "ArchitectureBaseline is required.")
    .ValidateOnStart();

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});
builder.Services.AddIndiaWorksApplication();
builder.Services.AddIndiaWorksInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddProductionSecurity(builder.Configuration, builder.Environment);

builder.Services
    .AddGraphQLServer()
    .AddQueryType<Query>()
    .AddMutationType<Mutation>()
    .AddErrorFilter<GraphQLErrorFilter>()
    .AddType<IndiaWorks.Api.GraphQL.E13.Types.JobModerationQueueConnection>()
    .AddType<IndiaWorks.Api.GraphQL.E13.Types.JobModerationQueueEdge>()
    .AddType<IndiaWorks.Api.GraphQL.E13.Types.JobModerationQueueNode>()
    .AddType<UserSessionInfoType>()
    .AddType<UserSessionPersonaEnumType>()
    .AddType<AuthSessionPayloadType>()
    .AddType<CreateOrganisationPayloadType>()
    .AddType<OrganisationSummaryType>()
    .AddType<EmployerSectorInputType>()
    .AddType<OrganisationInvitationSummaryType>()
    .AddType<InviteMemberPayloadType>()
    .AddType<AcceptInvitationPayloadType>()
    .AddType<RevokeInvitationPayloadType>()
    .AddTypeExtension<SessionQueries>()
    .AddTypeExtension<SessionMutations>()
    .AddTypeExtension<OrganisationQueries>()
    .AddTypeExtension<OrganisationMutations>()
    .AddTypeExtension<InvitationQueries>()
    .AddTypeExtension<InvitationMutations>()
    .AddTypeExtension<TaxonomyAndGeographyQueries>()
        .AddTypeExtension<JobSearchQueries>()
        .AddTypeExtension<CandidateAccessStatusQueries>()
        .AddTypeExtension<UnlockCandidateProfileMutations>()
        .AddTypeExtension<RoleTemplateDefaultQueries>()
        .AddTypeExtension<ExposeMutations>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E04.CreateQueries>()
        .AddTypeExtension<CandidateQueries>()
        .AddTypeExtension<CandidateMutations>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E09.SavedJobQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E09.SavedJobMutations>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E09.NotificationQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E09.NotificationMutations>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E08.CandidateContactQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E08.CandidateContactMutations>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E08.CandidateApplicationQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E08.CandidateApplicationMutations>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E10.JobApplicantQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E10.RecruitingCrmQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E10.RecruitingCrmMutations>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E11.CandidateSearchQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E11.ImplementMutations>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E12.PromotionProductQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E12.ImplementMutations>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E13.ImplementMutations>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E13.JobModerationQueueQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E15.ExposeQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E15.EnableQueries>()
        .AddDataLoader<IndiaWorks.Api.GraphQL.E15.DataLoaders.OrganisationBatchDataLoader>()
        .AddDataLoader<IndiaWorks.Api.GraphQL.E15.DataLoaders.JobPostingBatchDataLoader>()
        .AddDataLoader<IndiaWorks.Api.GraphQL.E15.DataLoaders.CandidateProfileBatchDataLoader>()
        .AddDataLoader<IndiaWorks.Api.GraphQL.E15.DataLoaders.RoleBatchDataLoader>()
        .AddDataLoader<IndiaWorks.Api.GraphQL.E15.DataLoaders.SkillBatchDataLoader>()
        .AddDataLoader<IndiaWorks.Api.GraphQL.E15.DataLoaders.GeographyBatchDataLoader>()
        .AddType<JobFamilySummaryType>()
        .AddType<RoleSummaryType>()
        .AddType<SpecialisationSummaryType>()
        .AddType<WorkContextSummaryType>()
        .AddType<SkillSummaryType>()
        .AddType<TaxonomyVersionSummaryType>()
        .AddType<GeographySummaryType>()
        .AddType<JobSearchInputType>()
        .AddType<RoleTemplateDefaultRequirementTypeType>()
        .AddType<RoleTemplateDefaultRequirementsPayloadType>()
        .AddType<CreateJobDraftPayloadType>()
        .AddType<UpdateJobDraftPayloadType>()
        .AddType<AddOnTypeEnumType>()
        .AddType<PurchaseAddOnInputType>()
        .AddType<PurchaseAddOnResultType>()
    .ModifyRequestOptions(options =>
    {
        options.IncludeExceptionDetails = builder.Environment.IsDevelopment();
    });

var app = builder.Build();

app.UseProductionSecurity(app.Environment);


app.MapGet("/", () => Results.Redirect("/health"))
    .WithName("IndiaWorks.Root");
app.MapGet("/ready", (Microsoft.Extensions.Options.IOptions<IndiaWorksApiOptions> options) =>
{
    var value = options.Value;
    return Results.Ok(new ServiceReadinessResponse(
        value.ServiceName,
        "ready",
        value.ArchitectureBaseline));
}).WithName(ApiEndpointNames.Readiness);
app.MapGet("/health/ready", (Microsoft.Extensions.Options.IOptions<IndiaWorksApiOptions> options) =>
{
    var value = options.Value;
    return Results.Ok(new ServiceReadinessResponse(
        value.ServiceName,
        "ready",
        value.ArchitectureBaseline));
});
app.MapHealthChecks("/health")
    .WithName(ApiEndpointNames.Health);

app.MapAuthOtpEndpoints();
app.MapPaymentWebhookEndpoints();

app.MapGraphQL("/graphql");

if (builder.Environment.IsDevelopment())
{
    app.MapNitroApp("/graphql/ui", "/graphql");
}

app.Run();

public partial class Program { }
