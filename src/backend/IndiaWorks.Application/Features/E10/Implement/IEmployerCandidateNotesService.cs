using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IEmployerCandidateNotesService
{
    Task<CreateEmployerCandidateNoteResult> CreateNoteAsync(
        CreateEmployerCandidateNoteRequest request,
        CancellationToken ct = default);

    Task<ListEmployerCandidateNotesResult> ListNotesAsync(
        ListEmployerCandidateNotesRequest request,
        CancellationToken ct = default);
}
