using IndiaWorks.Application.Features.E01.Implement;
namespace IndiaWorks.Api.Security;
public sealed class PlatformAdminAccess(IHttpContextAccessor accessor, IConfiguration configuration) : IPlatformAdminAccess
{
    public bool IsProvisioned(Guid userId) => userId != Guid.Empty && (configuration.GetSection("IndiaWorks:Security:PlatformAdminUserIds").Get<string[]>() ?? []).Any(value => Guid.TryParse(value, out var id) && id == userId);
    public bool IsActive(Guid userId) => IsProvisioned(userId) && accessor.HttpContext?.User.Identity?.IsAuthenticated == true && accessor.HttpContext.User.FindFirst("persona")?.Value == "Admin" && Guid.TryParse(accessor.HttpContext.User.FindFirst("sub")?.Value, out var signedId) && signedId == userId;
}
