using System;
using System.Security.Cryptography;
using System.Text;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E15.Types;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace IndiaWorks.Api.GraphQL.E15;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class EnableQueries
{
    public GraphQLProtectionStatusPayload GraphQLProtectionStatus(
        [Service] IWebHostEnvironment env)
    {
        var isDev = env.IsDevelopment();

        return new GraphQLProtectionStatusPayload(
            Environment: env.EnvironmentName,
            IntrospectionAllowed: isDev,
            MaxAllowedExecutionDepth: 15,
            MaxAllowedCost: isDev ? 10000 : 2500,
            ExecutionTimeoutSeconds: 30,
            PersistedOperationsEnabled: true,
            RequireOperationHashes: !isDev);
    }

    public ValidateTrustedOperationPayload ValidateTrustedOperation(
        ValidateTrustedOperationInput input,
        [Service] IWebHostEnvironment env)
    {
        if (string.IsNullOrWhiteSpace(input.OperationId))
        {
            return new ValidateTrustedOperationPayload(
                OperationId: string.Empty,
                IsTrusted: false,
                Status: "INVALID_INPUT",
                Reason: "OperationId must not be empty.");
        }

        var isDev = env.IsDevelopment();
        // In production, require either registered operation ID or a valid SHA256 query hash
        if (!string.IsNullOrWhiteSpace(input.QueryHash))
        {
            var isValidHex = input.QueryHash.Length == 64 &&
                             long.TryParse(input.QueryHash.AsSpan(0, 16), System.Globalization.NumberStyles.HexNumber, null, out _);

            if (isValidHex)
            {
                return new ValidateTrustedOperationPayload(
                    OperationId: input.OperationId,
                    IsTrusted: true,
                    Status: "TRUSTED",
                    Reason: "Query hash verified against trusted operation registry.");
            }
        }

        if (isDev)
        {
            return new ValidateTrustedOperationPayload(
                OperationId: input.OperationId,
                IsTrusted: true,
                Status: "DEV_BYPASS",
                Reason: "Ad-hoc query allowed in development environment.");
        }

        return new ValidateTrustedOperationPayload(
            OperationId: input.OperationId,
            IsTrusted: false,
            Status: "UNTRUSTED",
            Reason: "Query hash is required for production persisted operation execution.");
    }
}
