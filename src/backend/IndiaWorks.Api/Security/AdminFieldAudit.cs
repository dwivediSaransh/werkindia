using HotChocolate;
using HotChocolate.Resolvers;
using IndiaWorks.Application.Features.E13.Create;
namespace IndiaWorks.Api.Security;
/// <summary>Persist an attempt before privileged execution; an unavailable audit store prevents execution.</summary>
public static class AdminFieldAudit
{
    public static async Task RunAsync(IMiddlewareContext context, FieldDelegate next, IHttpContextAccessor accessor, string operation)
    {
        Guid actor;
        try { actor = AuthenticatedCaller.RequireAdmin(accessor); }
        catch (GraphQLException)
        {
            if (accessor.HttpContext?.User.Identity?.IsAuthenticated == true && Guid.TryParse(accessor.HttpContext.User.FindFirst("sub")?.Value, out var rejectedActor))
                await context.Service<IAdminAuditStore>().RecordAsync(AdminAuditRecord.FailAttempt("graphql." + operation, rejectedActor, null, "ACCESS_DENIED", accessor.HttpContext.TraceIdentifier, "Denied", "FORBIDDEN", null), context.RequestAborted);
            throw;
        }
        Guid? organisation = null; Guid? target = null; string? reason = null;
        foreach (var argument in context.Selection.Field.Arguments)
        {
            var value = context.ArgumentValue<object?>(argument.Name);
            if (argument.Name.Equals("organisationId", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(value?.ToString(), out var directId)) organisation = directId;
            if (argument.Name.Equals("input", StringComparison.OrdinalIgnoreCase))
            {
                var organisationValue = Read(value, "OrganisationId");
                if (Guid.TryParse(organisationValue?.ToString(), out var id)) organisation = id;
                reason = Read(value, "Reason")?.ToString();
                if (Guid.TryParse(Read(value, "JobPostingId")?.ToString(), out var jobId)) target = jobId;
            }
        }
        var correlation = accessor.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N");
        var audit = AdminAuditRecord.SuccessAttempt("graphql." + operation, actor, organisation, (target.HasValue ? "Job " + target.Value.ToString("N") + "; " : "") + (reason ?? "PRIVILEGED_READ_OR_OPERATION"), correlation);
        var store = context.Service<IAdminAuditStore>();
        await store.RecordAsync(audit with { Outcome = "Started" }, context.RequestAborted);
        try
        {
            if (context.Selection.DeclaringType.Name == "Mutation" && (string.IsNullOrWhiteSpace(reason) || reason.Length > 1000))
                throw new GraphQLException(ErrorBuilder.New().SetCode("REASON_REQUIRED").SetMessage("Provide an audit reason of up to 1000 characters.").Build());
            await next(context);
            await store.RecordAsync(audit with { Id = Guid.NewGuid(), Outcome = "Completed", OccurredAt = DateTime.UtcNow }, context.RequestAborted);
        }
        catch
        {
            await store.RecordAsync(audit with { Id = Guid.NewGuid(), Outcome = "Failed", ErrorCode = "ACTION_FAILED", OccurredAt = DateTime.UtcNow }, CancellationToken.None);
            throw;
        }
    }
    private static object? Read(object? value, string name)
    {
        if (value is IReadOnlyDictionary<string, object?> dictionary) return dictionary.FirstOrDefault(x => x.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
        return value?.GetType().GetProperties().FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.GetValue(value);
    }
}
