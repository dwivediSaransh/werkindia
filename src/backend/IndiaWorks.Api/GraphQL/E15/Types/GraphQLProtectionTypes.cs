using System;

namespace IndiaWorks.Api.GraphQL.E15.Types;

public sealed record GraphQLProtectionStatusPayload(
    string Environment,
    bool IntrospectionAllowed,
    int MaxAllowedExecutionDepth,
    int MaxAllowedCost,
    int ExecutionTimeoutSeconds,
    bool PersistedOperationsEnabled,
    bool RequireOperationHashes);

public sealed record ValidateTrustedOperationInput(
    string OperationId,
    string? OperationName,
    string? QueryHash);

public sealed record ValidateTrustedOperationPayload(
    string OperationId,
    bool IsTrusted,
    string Status,
    string? Reason);
