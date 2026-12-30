using HotChocolate;
using HotChocolate.Resolvers;

namespace IndiaWorks.Api.Security;

/// <summary>Product fields are private by default; only explicitly public catalogue fields are anonymous.</summary>
public static class ProductFieldSecurity
{
    private static readonly HashSet<string> PublicQueries = new(StringComparer.Ordinal)
    {
        "health", "jobSearch", "jobSearchFacets", "jobFeed", "jobDetail", "publicJob",
        "jobFamilies", "roles", "specialisations", "workContexts", "skills", "nationalOccupations",
        "taxonomyVersions", "geographies", "geographyHierarchy", "subscriptionPlans", "getPlans", "promotionProducts"
    };

    public static FieldMiddleware Middleware => next => async context =>
    {
        var type = context.Selection.DeclaringType.Name;
        var fieldName = context.Selection.Field.Name;
        if (type is "Query" or "Mutation" && !fieldName.StartsWith("__", StringComparison.Ordinal))
        {
            var accessor = context.Service<IHttpContextAccessor>();
            if (fieldName.StartsWith("batch", StringComparison.Ordinal) ||
                fieldName is "jobModerationQueue" or "organisationVerificationEvidence" or
                "approveJobModeration" or "rejectJobModeration" or "suspendJobModeration" or
                "approveOrganisationVerification" or "rejectOrganisationVerification" or "graphQLProtectionStatus" or "validateTrustedOperation")
            {
                await AdminFieldAudit.RunAsync(context, next, accessor, fieldName);
                return;
            }
            else if (type == "Mutation" || !PublicQueries.Contains(fieldName))
            {
                var caller = AuthenticatedCaller.Require(accessor);
                if (BillingMutations.Contains(fieldName) && accessor.HttpContext?.User.FindFirst("persona")?.Value != "Employer") throw Denied();
                foreach (var argument in context.Selection.Field.Arguments)
                    await ValidateScopeAsync(context.ArgumentValue<object?>(argument.Name), argument.Name, caller, fieldName, context);
            }
        }
        await next(context);
    };
    private static readonly HashSet<string> ActorNames = new(StringComparer.OrdinalIgnoreCase)
    { "callerUserId", "callerUserAccountId", "userId", "creatorUserAccountId", "invitedByUserAccountId", "acceptedByUserAccountId", "revokedByUserAccountId", "reporterUserId" };
    private static readonly HashSet<string> BillingMutations = new(StringComparer.Ordinal)
    { "createCheckoutSession", "changePlan", "cancelSubscription", "purchaseAddOn", "confirmCheckout", "cancelCheckout" };

    private static async Task ValidateScopeAsync(object? value, string name, Guid caller, string operation, IMiddlewareContext context)
    {
        if (value is null) return;
        if (ActorNames.Contains(name) && Guid.TryParse(value.ToString(), out var actor) && actor != caller)
            throw Denied();
        if (name.Equals("organisationId", StringComparison.OrdinalIgnoreCase) && Guid.TryParse(value.ToString(), out var organisation))
        {
            var members = context.Service<IndiaWorks.Application.Features.E02.Implement.IOrganisationMembershipRepository>();
            var member = await members.GetAsync(organisation, caller, context.RequestAborted);
            if (member is not { Status: IndiaWorks.Domain.E02.MembershipStatus.Active }) throw Denied();
            if (BillingMutations.Contains(operation) && member.Role is not (IndiaWorks.Domain.E02.OrganisationRole.Owner or IndiaWorks.Domain.E02.OrganisationRole.Admin or IndiaWorks.Domain.E02.OrganisationRole.BillingAdmin)) throw Denied();
        }
        if (name.Equals("input", StringComparison.OrdinalIgnoreCase))
        {
            if (value is IReadOnlyDictionary<string, object?> dictionary)
            {
                foreach (var item in dictionary) await ValidateScopeAsync(item.Value, item.Key, caller, operation, context);
            }
            else foreach (var property in value.GetType().GetProperties())
                if (ActorNames.Contains(property.Name) || property.Name.Equals("OrganisationId", StringComparison.OrdinalIgnoreCase))
                    await ValidateScopeAsync(property.GetValue(value), property.Name, caller, operation, context);
        }
    }
    private static GraphQLException Denied() => new(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Access denied.").Build());

}
