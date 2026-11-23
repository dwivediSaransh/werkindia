using System;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IRecruiterOwnerAssignmentService
{
    Task<RecruiterOwnerAssignmentResult> AssignOwnerAsync(
        AssignRecruiterOwnerRequest request,
        CancellationToken ct = default);

    Task<RecruiterOwnerAssignmentResult> ClearOwnerAsync(
        Guid organisationId,
        Guid candidateProfileId,
        Guid? callerUserId = null,
        CancellationToken ct = default);

    Task<ReassignMemberRelationshipsResult> ReassignOrClearMemberRelationshipsAsync(
        ReassignRemovedMemberRelationshipsRequest request,
        CancellationToken ct = default);
}
