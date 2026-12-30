using HotChocolate;

namespace IndiaWorks.Api.Security;

public static class AuthenticatedCaller
{
    // Platform administrators are provisioned by operators, never by tenant membership or persona input.
    public static Guid RequireAdmin(IHttpContextAccessor accessor, Guid? supplied = null)
    {
        var caller = Require(accessor, supplied);
        if (accessor.HttpContext?.User.FindFirst("persona")?.Value != "Admin")
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Platform administrator access is required.").Build());
        var configuration = accessor.HttpContext!.RequestServices.GetRequiredService<IConfiguration>();
        var allowed = configuration.GetSection("IndiaWorks:Security:PlatformAdminUserIds").Get<string[]>() ?? [];
        if (!allowed.Any(value => Guid.TryParse(value, out var id) && id == caller))
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Platform administrator access is required.").Build());
        return caller;
    }

    public static Guid RequireCandidate(IHttpContextAccessor accessor)
    {
        var caller = Require(accessor);
        if (!string.Equals(accessor.HttpContext?.User.FindFirst("persona")?.Value, "Candidate", StringComparison.OrdinalIgnoreCase))
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Candidate sign-in is required.").Build());
        return caller;
    }

    public static Guid Require(IHttpContextAccessor? accessor, Guid? supplied = null)
    {
        if (accessor?.HttpContext?.User.Identity?.IsAuthenticated != true || !Guid.TryParse(accessor?.HttpContext?.User.FindFirst("sub")?.Value, out var userId) || userId == Guid.Empty)
            throw new GraphQLException(ErrorBuilder.New().SetCode("UNAUTHENTICATED").SetMessage("Sign in to continue.").Build());
        if (supplied.HasValue && supplied.Value != userId)
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Access denied.").Build());
        return userId;
    }
}
