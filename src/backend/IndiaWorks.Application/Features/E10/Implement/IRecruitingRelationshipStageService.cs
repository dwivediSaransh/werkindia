using System;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IRecruitingRelationshipStageService
{
    Task<RecruitingRelationshipStageResult> UpsertStageAsync(
        RecruitingRelationshipStageRequest request,
        CancellationToken ct = default);

    Task<RecruitingRelationshipStageResult> GetRelationshipAsync(
        Guid organisationId,
        Guid candidateProfileId,
        Guid? callerUserId = null,
        CancellationToken ct = default);
}
