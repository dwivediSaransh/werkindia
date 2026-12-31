using Microsoft.AspNetCore.RateLimiting;
using HotChocolate.Execution;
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
using IndiaWorks.Api.Health;
using IndiaWorks.Api.Options;
using IndiaWorks.Api.Routing;
using IndiaWorks.Api.Rest.E01;
using IndiaWorks.Api.Rest.E04;
using IndiaWorks.Api.Rest.E09;
using IndiaWorks.Application;
using IndiaWorks.Contracts.Health;
using IndiaWorks.Domain;
using IndiaWorks.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
var employerEmailConfigurationFile = builder.Configuration["IndiaWorks:EmployerEmail:ConfigurationFile"];
if (!string.IsNullOrWhiteSpace(employerEmailConfigurationFile))
{
    if (!System.IO.Path.IsPathFullyQualified(employerEmailConfigurationFile) || !File.Exists(employerEmailConfigurationFile))
        throw new InvalidOperationException("Employer email configuration file is unavailable.");
    builder.Configuration.AddJsonFile(employerEmailConfigurationFile, optional: false, reloadOnChange: false);
}


var firebaseConfigurationFile = builder.Configuration["IndiaWorks:FirebasePhone:ConfigurationFile"];
if (!string.IsNullOrWhiteSpace(firebaseConfigurationFile))
{
    if (!System.IO.Path.IsPathFullyQualified(firebaseConfigurationFile) || !File.Exists(firebaseConfigurationFile))
        throw new InvalidOperationException("Firebase configuration file is unavailable.");
    builder.Configuration.AddJsonFile(firebaseConfigurationFile, optional: false, reloadOnChange: false);
}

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
builder.Services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>(
    "sql-schema",
    tags: [DatabaseReadinessCheck.Tag],
    timeout: TimeSpan.FromSeconds(3));
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});
builder.Services.AddIndiaWorksApplication();
var signingKey = builder.Configuration["IndiaWorks:Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("IndiaWorks JWT signing configuration is required.");
    signingKey = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
}
if (Convert.FromBase64String(signingKey).Length < 32)
    throw new InvalidOperationException("IndiaWorks JWT signing key must contain at least 32 random bytes.");
builder.Services.AddSingleton(new IndiaWorks.Application.Features.E01.Create.JwtSettings("IndiaWorks", "IndiaWorks", SigningKey: signingKey));
builder.Services.AddIndiaWorksInfrastructure(builder.Configuration);
var firebasePhone = builder.Configuration.GetSection("IndiaWorks:FirebasePhone").Get<IndiaWorks.Infrastructure.Auth.FirebasePhoneOptions>() ?? new();
firebasePhone.Validate(builder.Environment.IsProduction());
builder.Services.AddSingleton(firebasePhone);
builder.Services.AddSingleton<IndiaWorks.Application.Features.E01.Implement.IFirebasePhoneVerifier, IndiaWorks.Infrastructure.Auth.FirebasePhoneVerifier>();
builder.Services.AddScoped<IndiaWorks.Application.Features.E01.Implement.FirebasePhoneSignIn>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.OnRejected = async (context, cancellation) => await context.HttpContext.Response.WriteAsJsonAsync(
        new { code = "RATE_LIMITED", message = "Too many sign-in attempts. Please wait and retry." }, cancellation);
    options.AddPolicy("firebase-phone-exchange", context => System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
        { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
});

if (builder.Configuration["IndiaWorks:Otp:Provider"] == "SendGrid")
{
    if (!builder.Environment.IsProduction() && !builder.Configuration.GetValue("IndiaWorks:Otp:RestrictRecipients", true))
        throw new InvalidOperationException("Non-production OTP delivery requires a recipient allowlist.");
    builder.Services.AddHttpClient<IndiaWorks.Application.Features.E01.Create.IOtpSender, SendGridOtpSender>(client => client.Timeout = TimeSpan.FromSeconds(20));
}
else if (builder.Environment.IsStaging())
    builder.Services.AddSingleton<IndiaWorks.Application.Features.E01.Create.IOtpSender, StagingOtpSender>();
else if (!builder.Environment.IsDevelopment())
    builder.Services.AddSingleton<IndiaWorks.Application.Features.E01.Create.IOtpSender, IndiaWorks.Application.Features.E01.Create.UnconfiguredOtpSender>();
builder.Services.AddOptions<IndiaWorks.Infrastructure.Notifications.EmployerEmailOptions>()
    .Bind(builder.Configuration.GetSection("IndiaWorks:EmployerEmail"))
    .Validate(o => !o.Enabled || (!string.IsNullOrWhiteSpace(o.ApiKey) && !string.IsNullOrWhiteSpace(o.FromEmail) &&
        Uri.TryCreate(o.PublicBaseUrl, UriKind.Absolute, out var uri) && uri.Scheme == "https"), "Employer email configuration is incomplete.")
    .Validate(o => !o.Enabled || builder.Environment.IsProduction() || (o.RestrictRecipients && !string.IsNullOrWhiteSpace(o.AllowedRecipientSha256)), "Non-production employer mail requires an explicit recipient allowlist.")
    .ValidateOnStart();
builder.Services.AddHttpClient<IndiaWorks.Application.Features.E09.Implement.IEmployerApplicationEmailSender, IndiaWorks.Infrastructure.Notifications.SendGridEmployerApplicationEmailSender>(client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHostedService<IndiaWorks.Api.Workers.EmployerApplicationEmailWorker>();
builder.Services.AddHttpClient<IndiaWorks.Application.Features.E04.Create.ICheckoutPaymentProvider, IndiaWorks.Infrastructure.Payments.E04.RazorpayCheckoutProvider>(client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IndiaWorks.Application.Features.E01.Implement.IPlatformAdminAccess, PlatformAdminAccess>();
builder.Services.AddProductionSecurity(builder.Configuration, builder.Environment);

builder.Services
    .AddGraphQLServer()
    .UseField(ProductFieldSecurity.Middleware)
    .AddQueryType<Query>()
    .AddTypeExtension<EmployerJobQueries>()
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
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E10.ApplicantUnlockQueries>()
        .AddTypeExtension<IndiaWorks.Api.GraphQL.E10.ApplicantUnlockMutations>()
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
if (firebasePhone.Enabled) _ = app.Services.GetRequiredService<IndiaWorks.Application.Features.E01.Implement.IFirebasePhoneVerifier>();
var schemaOutput = builder.Configuration["IndiaWorks:ExportGraphQLSchema"];
if (!string.IsNullOrWhiteSpace(schemaOutput))
{
    if (!app.Environment.IsDevelopment() || !System.IO.Path.IsPathFullyQualified(schemaOutput))
        throw new InvalidOperationException("Schema export requires Development and an absolute output path.");
    var executor = await app.Services.GetRequestExecutorAsync();
    await File.WriteAllTextAsync(schemaOutput, executor.Schema.ToString());
    return;
}
var checkoutProbe = builder.Configuration["IndiaWorks:ProbeCheckoutOrganisation"];
if (!string.IsNullOrWhiteSpace(checkoutProbe))
{
    if (!Guid.TryParse(checkoutProbe, out var organisation)) throw new InvalidOperationException("Invalid checkout probe organisation.");
    await using var scope = app.Services.CreateAsyncScope();
    var plans = scope.ServiceProvider.GetRequiredService<IndiaWorks.Application.Features.E04.Implement.ISubscriptionPlanRepository>();
    var plan = await plans.GetByCodeAsync("STARTER");
    var checkout = await scope.ServiceProvider.GetRequiredService<IndiaWorks.Application.Features.E04.Create.SubscriptionCheckoutService>().StartAsync(organisation, plan!.Id, CancellationToken.None);
    Console.WriteLine(JsonSerializer.Serialize(new { checkout.Success, checkout.CheckoutId, checkout.ErrorCode, CreatesCharge = false }));
    if (!checkout.Success) Environment.ExitCode = 1;
    return;
}
if (builder.Configuration.GetValue<bool>("IndiaWorks:SeedPromotionalPricing"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await IndiaWorks.Infrastructure.Persistence.Seed.PromotionalPricingSeed.ApplyAsync(scope.ServiceProvider.GetRequiredService<IndiaWorks.Infrastructure.Persistence.AppDbContext>());
    return;
}
if (builder.Configuration.GetValue<bool>("IndiaWorks:SeedReferenceData"))
{
    if (!app.Environment.IsStaging() && !app.Environment.IsDevelopment())
        throw new InvalidOperationException("Reference bootstrap is restricted to non-production environments.");
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<IndiaWorks.Infrastructure.Persistence.AppDbContext>();
    if (!await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AnyAsync(database.Roles))
    {
        var seed = await File.ReadAllTextAsync(System.IO.Path.Combine(AppContext.BaseDirectory, "seed-core-job-families-and-canonical-roles.json"));
        await IndiaWorks.Infrastructure.Persistence.Seed.CreateVersionedTaxonomySeedImporter.SeedAsync(database, seed);
    }
    var pilotTaxonomy = await File.ReadAllTextAsync(
        System.IO.Path.Combine(AppContext.BaseDirectory, "seed-malad-pilot-taxonomy.json"));
    await using (var transaction = await database.Database.BeginTransactionAsync())
    {
        await IndiaWorks.Infrastructure.Persistence.Seed.CreateVersionedTaxonomySeedImporter.SeedAsync(database, pilotTaxonomy);
        await transaction.CommitAsync();
    }

    if (!await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AnyAsync(database.Geographies))
        await IndiaWorks.Infrastructure.Persistence.Seed.GeographyStarterSeed.SeedAsync(database,
            await File.ReadAllTextAsync(System.IO.Path.Combine(AppContext.BaseDirectory, "seed-india-geography-starter-dataset-for-development.json")));
    if (!await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AnyAsync(database.SubscriptionPlans, x => x.Code == "FREE_EVALUATION"))
        await IndiaWorks.Infrastructure.Persistence.Seed.CreatePlanSeedImporter.SeedAsync(database,
            await File.ReadAllTextAsync(System.IO.Path.Combine(AppContext.BaseDirectory, "seed-free-evaluation-and-paid-plan-skeletons.json")));
    return;
}

app.UseProductionSecurity(app.Environment);
app.UseRateLimiter();
app.UseMiddleware<AccessTokenMiddleware>();


app.MapGet("/", () => Results.Redirect("/health"))
    .WithName("IndiaWorks.Root");
app.MapGet("/ready", GetReadinessAsync).WithName(ApiEndpointNames.Readiness);
app.MapGet("/health/ready", GetReadinessAsync);
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false })
    .WithName(ApiEndpointNames.Health);

app.MapAuthOtpEndpoints();
app.MapFirebasePhoneEndpoints();
app.MapPaymentWebhookEndpoints();
app.MapPublicJobLinkEndpoints();

app.MapGraphQL("/graphql");

if (builder.Environment.IsDevelopment())
{
    app.MapNitroApp("/graphql/ui", "/graphql");
}

app.Run();

static async Task<IResult> GetReadinessAsync(
    IOptions<IndiaWorksApiOptions> options,
    HealthCheckService checks,
    HttpContext context)
{
    var report = await checks.CheckHealthAsync(
        check => check.Tags.Contains(DatabaseReadinessCheck.Tag), context.RequestAborted);
    var ready = report.Status == HealthStatus.Healthy;
    var response = new ServiceReadinessResponse(
        options.Value.ServiceName,
        ready ? "ready" : "not-ready",
        options.Value.ArchitectureBaseline);
    context.Response.Headers.CacheControl = "no-store";
    return Results.Json(response, statusCode: ready ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
}

public partial class Program { }

