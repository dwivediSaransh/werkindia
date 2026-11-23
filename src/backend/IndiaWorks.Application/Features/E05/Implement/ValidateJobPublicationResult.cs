using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
///Result of validating a job posting for publication.
/// </summary>
public sealed record ValidateJobPublicationResult(
    bool IsSuccess,
    Guid? JobPostingId,
    bool ValidationPassed,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static ValidateJobPublicationResult Ok(Guid jobPostingId) =>
        new(true, jobPostingId, true);

    public static ValidateJobPublicationResult Fail(
        string errorCode,
        string errorMessage,
        Guid? jobPostingId = null) =>
        new(false, jobPostingId, false, errorCode, errorMessage);
}