using HotChocolate.Types;
using IndiaWorks.Domain.E11;

namespace IndiaWorks.Api.GraphQL.E11.Types;

public sealed class RevealCandidateContactPayload
{
    public bool Success { get; set; }
    public CandidateContactRevealReadModel? Reveal { get; set; }
    public bool WasAlreadyRevealed { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}