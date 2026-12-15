using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace IndiaWorks.Api.Security;

public static class SecurityServiceCollectionExtensions
{
    public const string ProductionCorsPolicy = "IndiaWorksProductionCors";

    private static readonly string[] ProductionOrigins =
    [
        "https://indiaworks.in",
        "https://app.indiaworks.in"
    ];

    private static readonly string[] DevelopmentOrigins =
    [
        "http://localhost:4200",
        "http://localhost:3000",
        "https://localhost:4200",
        "https://localhost:3000"
    ];

    public static IServiceCollection AddProductionSecurity(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var configuredOrigins = configuration
            .GetSection("IndiaWorks:Cors:AllowedOrigins")
            .Get<string[]>() ?? [];

        var allowedOrigins = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var origin in ProductionOrigins)
        {
            allowedOrigins.Add(origin);
        }
        foreach (var origin in configuredOrigins)
        {
            if (!string.IsNullOrWhiteSpace(origin))
            {
                allowedOrigins.Add(origin.Trim());
            }
        }
        if (environment.IsDevelopment())
        {
            foreach (var origin in DevelopmentOrigins)
            {
                allowedOrigins.Add(origin);
            }
        }

        var effectiveOrigins = allowedOrigins.ToArray();

        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.WithOrigins(effectiveOrigins)
                      .AllowCredentials()
                      .AllowAnyHeader()
                      .AllowAnyMethod();
            });

            options.AddPolicy(ProductionCorsPolicy, policy =>
            {
                policy.WithOrigins(effectiveOrigins)
                      .AllowCredentials()
                      .AllowAnyHeader()
                      .AllowAnyMethod();
            });
        });

        if (!environment.IsDevelopment())
        {
            services.AddHsts(options =>
            {
                options.Preload = true;
                options.IncludeSubDomains = true;
                options.MaxAge = TimeSpan.FromDays(365);
                options.ExcludedHosts.Clear();
            });
        }

        return services;
    }

    public static IApplicationBuilder UseProductionSecurity(
        this IApplicationBuilder app,
        IWebHostEnvironment environment)
    {
        if (!environment.IsDevelopment())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseCors(ProductionCorsPolicy);
        app.UseMiddleware<SecurityHeadersMiddleware>();

        return app;
    }
}
