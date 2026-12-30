using IndiaWorks.Application.Features.E09.Implement;

namespace IndiaWorks.Api.Rest.E09;

public static class PublicJobLinkEndpoints
{
    public static IEndpointRouteBuilder MapPublicJobLinkEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/public/job-links/{code}", ResolveAsync);
        return app;
    }

    private static async Task<IResult> ResolveAsync(string code, string? s, HttpContext http, JobLinkService service, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        Guid? shareId = null;
        if (s is not null)
        {
            if (!Guid.TryParse(s, out var parsed) || parsed == Guid.Empty)
                return Results.BadRequest(new { ErrorCode = JobLinkErrorCodes.ValidationFailed });
            shareId = parsed;
        }

        var result = await service.ResolvePublicJobAsync(code, ct, shareId);
        if (result.Success) return Results.Redirect(result.CanonicalUrl!);
        var status = result.ErrorCode switch
        {
            JobLinkErrorCodes.ValidationFailed => StatusCodes.Status400BadRequest,
            JobLinkErrorCodes.Inactive or JobLinkErrorCodes.Expired => StatusCodes.Status410Gone,
            JobLinkErrorCodes.NotFound => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status503ServiceUnavailable
        };
        return Results.Json(new { result.ErrorCode, result.ErrorMessage }, statusCode: status);
    }
}
