using System.IdentityModel.Tokens.Jwt;
using IndiaWorks.Application.Features.E01.Create;
using Microsoft.IdentityModel.Tokens;

namespace IndiaWorks.Api.Security;

public sealed class AccessTokenMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, JwtSettings settings)
    {
        var header = context.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            // The separate header preserves the IIS staging access challenge.
            header = context.Request.Headers["X-IndiaWorks-Authorization"].ToString();
        }

        if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
                context.User = handler.ValidateToken(header[7..], new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(settings.SigningKey!)),
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
                }, out _);
            }
            catch (Exception exception) when (exception is SecurityTokenException or ArgumentException)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { code = "UNAUTHENTICATED", message = "The access token is invalid or expired." });
                return;
            }
        }

        await next(context);
    }
}
