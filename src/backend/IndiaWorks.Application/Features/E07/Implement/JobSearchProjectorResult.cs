using IndiaWorks.Domain.E07;

namespace IndiaWorks.Application.Features.E07.Implement;

public sealed record ProjectJobResult(
    bool IsSuccess,
    JobSearchReadModel? Projection,
    string? ErrorCode,
    string? ErrorMessage
)
{
    public static ProjectJobResult Success(JobSearchReadModel? readModel) =>
        new(true, readModel, null, null);

    public static ProjectJobResult Failure(string errorCode, string errorMessage) =>
        new(false, null, errorCode, errorMessage);
}

public sealed record RebuildProjectionsResult(
    bool IsSuccess,
    int RebuiltCount,
    string? ErrorCode,
    string? ErrorMessage
)
{
    public static RebuildProjectionsResult Success(int count) =>
        new(true, count, null, null);

    public static RebuildProjectionsResult Failure(string errorCode, string errorMessage) =>
        new(false, 0, errorCode, errorMessage);
}
