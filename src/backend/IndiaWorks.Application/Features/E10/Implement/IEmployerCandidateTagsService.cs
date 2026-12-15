using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IEmployerCandidateTagsService
{
    Task<CreateEmployerCandidateTagResult> CreateTagAsync(
        CreateEmployerCandidateTagRequest request,
        CancellationToken ct = default);

    Task<AssignEmployerCandidateTagResult> AssignTagAsync(
        AssignEmployerCandidateTagRequest request,
        CancellationToken ct = default);

    Task<UnassignEmployerCandidateTagResult> UnassignTagAsync(
        UnassignEmployerCandidateTagRequest request,
        CancellationToken ct = default);

    Task<ListEmployerCandidateTagsResult> ListTagsAsync(
        ListEmployerCandidateTagsRequest request,
        CancellationToken ct = default);
}
