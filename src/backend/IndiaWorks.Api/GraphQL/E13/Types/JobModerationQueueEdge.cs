namespace IndiaWorks.Api.GraphQL.E13.Types;

/// <summary>
/// GraphQL edge of the job moderation queue connection.
/// </summary>
public sealed record JobModerationQueueEdge(
    string Cursor,
    JobModerationQueueNode Node);
