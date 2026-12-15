namespace IndiaWorks.Application.Features.E13.Queue;

public sealed record PageInfoDto(
    bool HasNextPage,
    bool HasPreviousPage,
    string? StartCursor,
    string? EndCursor);
