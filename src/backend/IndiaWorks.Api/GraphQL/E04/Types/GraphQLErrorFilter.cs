using HotChocolate.Execution;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Ensures that only safe, machine-readable error codes are returned in production.
/// </summary>
public sealed class GraphQLErrorFilter : IErrorFilter
{
    public IError OnError(IError error)
    {
        // If the error already has a custom code (like VALIDATION_FAILED, FORBIDDEN, etc.) we preserve it.
        // Otherwise, we replace it with INTERNAL_ERROR to avoid leaking exception details.
        if (error.Exception is not null)
        {
            // Check if the error already has a code in the extensions (which we set in our GraphQLException)
            if (error.Extensions != null && error.Extensions.ContainsKey("code"))
            {
                // Preserve the error as is (it already has a code we set)
                return error;
            }

            // Otherwise, it's an unhandled exception: replace with INTERNAL_ERROR.
            return error
                .WithCode("INTERNAL_ERROR")
                .WithMessage("An unexpected error occurred.");
        }

        return error;
    }
}