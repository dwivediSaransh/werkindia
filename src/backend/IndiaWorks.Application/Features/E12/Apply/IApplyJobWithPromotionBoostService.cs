using IndiaWorks.Application.Features.E12.Apply;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E12.Apply;

/// <summary>
/// Service to apply for a job with promotion boost consideration.
/// </summary>
public interface IApplyJobWithPromotionBoostService
{
    /// <summary>
    /// Prepares the application by checking eligibility, readiness, and promotion boost without changing state.
    /// </summary>
    Task<ApplyJobWithPromotionBoostResult> PrepareAsync(ApplyJobWithPromotionBoostRequest request, CancellationToken ct = default);

    /// <summary>
    /// Applies for the job with promotion boost consideration, validating screening answers and creating the application if eligible.
    /// </summary>
    Task<ApplyJobWithPromotionBoostResult> ApplyAsync(ApplyJobWithPromotionBoostRequest request, CancellationToken ct = default);
}