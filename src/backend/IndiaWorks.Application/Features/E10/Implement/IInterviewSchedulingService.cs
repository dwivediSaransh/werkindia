using System;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E10.Implement;

public interface IInterviewSchedulingService
{
    Task<InterviewSchedulingResult> ScheduleInterviewAsync(
        ScheduleInterviewRequest request,
        CancellationToken ct = default);

    Task<InterviewSchedulingResult> RescheduleInterviewAsync(
        RescheduleInterviewRequest request,
        CancellationToken ct = default);

    Task<InterviewSchedulingResult> CancelInterviewAsync(
        CancelInterviewRequest request,
        CancellationToken ct = default);

    Task<InterviewSchedulingResult> CompleteInterviewAsync(
        CompleteInterviewRequest request,
        CancellationToken ct = default);

    Task<InterviewListResult> GetInterviewsByApplicationAsync(
        Guid organisationId,
        Guid applicationId,
        Guid? callerUserId = null,
        CancellationToken ct = default);

    Task<InterviewSchedulingResult> GetInterviewByIdAsync(
        Guid organisationId,
        Guid interviewId,
        Guid? callerUserId = null,
        CancellationToken ct = default);
}
