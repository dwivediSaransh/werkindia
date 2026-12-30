using IndiaWorks.Application.Features.E01.Implement;
using IndiaWorks.Contracts.E01;
using IndiaWorks.Infrastructure.Auth;
using Microsoft.AspNetCore.Mvc;

namespace IndiaWorks.Api.Rest.E01;

public static class FirebasePhoneEndpoints
{
    public sealed record ExchangeRequest(string? IdToken, string Persona = "Candidate");
    public static IEndpointRouteBuilder MapFirebasePhoneEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/auth/otp/firebase/config", (FirebasePhoneOptions options, HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return options.Enabled
                ? Results.Ok((object)new { enabled = true, options.ProjectId, options.ApiKey, options.AuthDomain, options.AppId })
                : Results.Ok((object)new { enabled = false });
        });
        app.MapPost("/api/auth/otp/firebase/exchange", async ([FromBody] ExchangeRequest request,
            FirebasePhoneSignIn signIn, HttpContext context, CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var result = await signIn.ExecuteAsync(request.IdToken, request.Persona, cancellationToken);
            if (!result.IsSuccess)
                return Results.Json(new VerifyErrorResponse(result.ErrorCode!, result.ErrorMessage!), statusCode: result.ErrorCode switch
                { "VALIDATION_FAILED" => 400, "FORBIDDEN" => 403, "PHONE_AUTH_UNAVAILABLE" => 503, _ => 401 });
            return Results.Ok(new VerifyResponse(result.AccountId!.Value, result.DisplayName!, result.Provider!,
                result.IsNewAccount!.Value, result.DeviceId!.Value, result.AccessToken!, result.ExpiresOn!.Value,
                result.SessionId, result.RefreshTokenHash));
        }).RequireRateLimiting("firebase-phone-exchange");
        return app;
    }
}
