using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E13.Types;
using IndiaWorks.Application.Features.E13.Implement;
using IndiaWorks.Application.Features.E13.MarketplaceReport;
using IndiaWorks.Application.Features.E13.Queue;
using IndiaWorks.Application.Features.E13.Add;
using IndiaWorks.Application.Features.E13.Create;
using IndiaWorks.Application.Features.E13.Verification;
using Microsoft.AspNetCore.Http;

namespace IndiaWorks.Api.GraphQL.E13;

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class ImplementMutations
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ImplementMutations(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    [GraphQLDescription("Reports a marketplace entity (job posting, organisation, candidate) for moderation.")]
    public async Task<ReportResult> ReportMarketplaceTarget(
        ReportMarketplaceInput input,
        [Service] IMarketplaceReportWorkflowService workflowService,
        [Service] IAbuseRateLimitPolicy rateLimitPolicy,
        CancellationToken cancellationToken)
    {
        var callerUserId = ResolveCallerUserId();

        await EnforceRateLimitAsync(
            rateLimitPolicy,
            AbuseRateLimitOperation.MarketplaceReport,
            callerUserId,
            cancellationToken);

        var request = new MarketplaceReportRequest(
            TargetType: input.TargetType,
            TargetId: input.TargetId,
            ReasonCode: input.ReasonCode,
            Details: input.Details,
            ReporterUserId: callerUserId);

        var result = await workflowService.SubmitReportAsync(request, cancellationToken);
        if (!result.Success)
        {
            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage(result.ErrorMessage ?? "Failed to submit marketplace report.")
                    .SetCode(result.ErrorCode ?? MarketplaceReportErrorCodes.ValidationFailed)
                    .Build());
        }

        return new ReportResult
        {
            Id = result.ReportId,
            Status = result.Status
        };
    }

    [GraphQLDescription("Reports a job posting specifically from candidate job detail view.")]
    public async Task<ReportResult> ReportJob(
        ReportJobInput input,
        [Service] IMarketplaceReportWorkflowService workflowService,
        [Service] IAbuseRateLimitPolicy rateLimitPolicy,
        CancellationToken cancellationToken)
    {
        var callerUserId = ResolveCallerUserId();

        await EnforceRateLimitAsync(
            rateLimitPolicy,
            AbuseRateLimitOperation.MarketplaceReport,
            callerUserId,
            cancellationToken);

        var request = new MarketplaceReportRequest(
            TargetType: "JobPosting",
            TargetId: input.JobPostingId,
            ReasonCode: input.ReasonCode,
            Details: input.Details,
            ReporterUserId: callerUserId);

        var result = await workflowService.SubmitReportAsync(request, cancellationToken);
        if (!result.Success)
        {
            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage(result.ErrorMessage ?? "Failed to report job.")
                    .SetCode(result.ErrorCode ?? MarketplaceReportErrorCodes.ValidationFailed)
                    .Build());
        }

        return new ReportResult
        {
            Id = result.ReportId,
            Status = result.Status
        };
    }

    [GraphQLDescription("Blocks or unblocks a candidate profile for an organisation (central enforcement service).")]
    public async Task<OrganisationCandidateBlockResult> BlockCandidate(
        CandidateBlockInput input,
        [Service] OrganisationCandidateBlockEnforcementService enforcementService,
        [Service] IAbuseRateLimitPolicy rateLimitPolicy,
        CancellationToken cancellationToken)
    {
        var callerUserId = IndiaWorks.Api.Security.AuthenticatedCaller.Require(_httpContextAccessor, input.CallerUserAccountId);

        await EnforceRateLimitAsync(
            rateLimitPolicy,
            AbuseRateLimitOperation.BlockCandidate,
            callerUserId,
            cancellationToken);

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: callerUserId,
            OrganisationId: input.OrganisationId,
            CandidateProfileId: input.CandidateProfileId,
            Action: ParseCandidateBlockAction(input.Action),
            Reason: input.Reason);

        var result = await enforcementService.ExecuteAsync(request, cancellationToken);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage(result.ErrorMessage ?? "Candidate block/unblock operation failed.")
                    .SetCode(result.ErrorCode ?? OrganisationCandidateBlockErrorCodes.ValidationFailed)
                    .Build());
        }

        // The application result keeps the domain enum; the GraphQL payload
        // exposes the block status as a deterministic display string ("Active"/"Inactive").
        return new OrganisationCandidateBlockResult
        {
            IsSuccess = result.IsSuccess,
            OrganisationId = result.OrganisationId,
            CandidateProfileId = result.CandidateProfileId,
            Status = result.Status?.ToString() ?? "Inactive",
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    private static async Task EnforceRateLimitAsync(
        IAbuseRateLimitPolicy rateLimitPolicy,
        AbuseRateLimitOperation operation,
        Guid callerUserId,
        CancellationToken cancellationToken)
    {
        var result = await rateLimitPolicy.CheckAndIncrementAsync(
            new RateLimitCheckRequest(operation, callerUserId.ToString()), cancellationToken);

        if (result.IsAllowed)
        {
            return;
        }

        throw new GraphQLException(
            ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Rate limit exceeded.")
                .SetCode(result.ErrorCode ?? AbuseRateLimitErrorCodes.RateLimited)
                .Build());
    }

    private static OrganisationCandidateBlockAction ParseCandidateBlockAction(string action)
    {
        return action switch
        {
            "Block" => OrganisationCandidateBlockAction.Block,
            "Unblock" => OrganisationCandidateBlockAction.Unblock,
            _ => throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage("Unsupported block action. Supported actions: Block, Unblock.")
                    .SetCode(OrganisationCandidateBlockErrorCodes.ValidationFailed)
                    .Build()),
        };
    }

    private Guid ResolveCallerUserId()
        => IndiaWorks.Api.Security.AuthenticatedCaller.Require(_httpContextAccessor);


    [GraphQLDescription("Approves a job moderation review with a reason.")]
    public async Task<IndiaWorks.Api.GraphQL.E13.Types.JobModerationDecisionResult> ApproveJobModeration(
        IndiaWorks.Api.GraphQL.E13.Types.JobModerationDecisionInput input,
        [Service] JobModerationQueueService service,
        [Service] IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository jobs,
        CancellationToken cancellationToken)
    {
        var adminScope = await AdminJobScopeAsync(input, jobs, cancellationToken);
        var appInput = new IndiaWorks.Application.Features.E13.Queue.JobModerationDecisionInput(
            input.JobPostingId,
            input.Decision,
            input.Reason,
            adminScope.Caller,
            adminScope.Organisation,
            input.CorrelationId);

        var applicationResult = await service.ApplyDecisionAsync(appInput, cancellationToken);

        if (!applicationResult.Success)
        {
            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage(applicationResult.ErrorMessage ?? "Decision application failed.")
                    .SetCode(applicationResult.ErrorCode ?? AddJobModerationReviewErrorCodes.ValidationFailed)
                    .Build());
        }

        return new IndiaWorks.Api.GraphQL.E13.Types.JobModerationDecisionResult
        {
            Success = applicationResult.Success,
            ReviewId = applicationResult.ReviewId,
            JobPostingId = applicationResult.JobPostingId,
            Status = applicationResult.Status?.ToString(),
            Reason = applicationResult.Reason,
            ErrorCode = applicationResult.ErrorCode,
            ErrorMessage = applicationResult.ErrorMessage
        };
    }

    [GraphQLDescription("Rejects a job moderation review with a reason.")]
    public async Task<IndiaWorks.Api.GraphQL.E13.Types.JobModerationDecisionResult> RejectJobModeration(
        IndiaWorks.Api.GraphQL.E13.Types.JobModerationDecisionInput input,
        [Service] JobModerationQueueService service,
        [Service] IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository jobs,
        CancellationToken cancellationToken)
    {
        var adminScope = await AdminJobScopeAsync(input, jobs, cancellationToken);
        var appInput = new IndiaWorks.Application.Features.E13.Queue.JobModerationDecisionInput(
            input.JobPostingId,
            input.Decision,
            input.Reason,
            adminScope.Caller,
            adminScope.Organisation,
            input.CorrelationId);

        var applicationResult = await service.ApplyDecisionAsync(appInput, cancellationToken);

        if (!applicationResult.Success)
        {
            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage(applicationResult.ErrorMessage ?? "Decision application failed.")
                    .SetCode(applicationResult.ErrorCode ?? AddJobModerationReviewErrorCodes.ValidationFailed)
                    .Build());
        }

        return new IndiaWorks.Api.GraphQL.E13.Types.JobModerationDecisionResult
        {
            Success = applicationResult.Success,
            ReviewId = applicationResult.ReviewId,
            JobPostingId = applicationResult.JobPostingId,
            Status = applicationResult.Status?.ToString(),
            Reason = applicationResult.Reason,
            ErrorCode = applicationResult.ErrorCode,
            ErrorMessage = applicationResult.ErrorMessage
        };
    }

    [GraphQLDescription("Suspends a job moderation review with a reason.")]
    public async Task<IndiaWorks.Api.GraphQL.E13.Types.JobModerationDecisionResult> SuspendJobModeration(
        IndiaWorks.Api.GraphQL.E13.Types.JobModerationDecisionInput input,
        [Service] JobModerationQueueService service,
        [Service] IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository jobs,
        CancellationToken cancellationToken)
    {
        var adminScope = await AdminJobScopeAsync(input, jobs, cancellationToken);
        var appInput = new IndiaWorks.Application.Features.E13.Queue.JobModerationDecisionInput(
            input.JobPostingId,
            input.Decision,
            input.Reason,
            adminScope.Caller,
            adminScope.Organisation,
            input.CorrelationId);

        var applicationResult = await service.ApplyDecisionAsync(appInput, cancellationToken);

        if (!applicationResult.Success)
        {
            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage(applicationResult.ErrorMessage ?? "Decision application failed.")
                    .SetCode(applicationResult.ErrorCode ?? AddJobModerationReviewErrorCodes.ValidationFailed)
                    .Build());
        }

        return new IndiaWorks.Api.GraphQL.E13.Types.JobModerationDecisionResult
        {
            Success = applicationResult.Success,
            ReviewId = applicationResult.ReviewId,
            JobPostingId = applicationResult.JobPostingId,
            Status = applicationResult.Success
                ? applicationResult.Status?.ToString()
                : (string?)null,
            Reason = applicationResult.Reason,
            ErrorCode = applicationResult.ErrorCode,
            ErrorMessage = applicationResult.ErrorMessage
        };
    }

    [GraphQLDescription("Approves an organisation's verification status, recomputes commercial identity fingerprint, and audits the admin action (IW8-251).")]
    public async Task<OrganisationVerificationDecisionPayload> ApproveOrganisationVerification(
        IndiaWorks.Api.GraphQL.E13.Types.ApproveOrganisationVerificationInput input,
        [Service] OrganisationVerificationAdminService service,
        CancellationToken cancellationToken)
    {
        var callerUserId = IndiaWorks.Api.Security.AuthenticatedCaller.RequireAdmin(_httpContextAccessor, input.CallerUserAccountId);

        var appInput = new IndiaWorks.Application.Features.E13.Verification.ApproveOrganisationVerificationInput(
            input.OrganisationId,
            callerUserId,
            input.Reason,
            input.CorrelationId);

        var result = await service.ApproveAsync(appInput, cancellationToken);
        if (!result.Success)
        {
            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage(result.ErrorMessage ?? "Approve organisation verification failed.")
                    .SetCode(result.ErrorCode ?? OrganisationVerificationErrorCodes.ValidationFailed)
                    .Build());
        }

        CommercialFingerprintStatus? fingerprint = null;
        if (result.CommercialFingerprint is not null)
        {
            fingerprint = new CommercialFingerprintStatus(
                result.CommercialFingerprint.HasFingerprint,
                result.CommercialFingerprint.FingerprintHex,
                result.CommercialFingerprint.VerifiedIdentifierCount);
        }

        return new OrganisationVerificationDecisionPayload
        {
            Success = result.Success,
            OrganisationId = result.OrganisationId,
            Status = result.Status,
            Reason = result.Reason,
            CommercialFingerprint = fingerprint
        };
    }

    [GraphQLDescription("Rejects an organisation's verification status with a reason, and audits the admin action (IW8-251).")]
    public async Task<OrganisationVerificationDecisionPayload> RejectOrganisationVerification(
        IndiaWorks.Api.GraphQL.E13.Types.RejectOrganisationVerificationInput input,
        [Service] OrganisationVerificationAdminService service,
        CancellationToken cancellationToken)
    {
        var callerUserId = IndiaWorks.Api.Security.AuthenticatedCaller.RequireAdmin(_httpContextAccessor, input.CallerUserAccountId);

        var appInput = new IndiaWorks.Application.Features.E13.Verification.RejectOrganisationVerificationInput(
            input.OrganisationId,
            callerUserId,
            input.Reason,
            input.CorrelationId);

        var result = await service.RejectAsync(appInput, cancellationToken);
        if (!result.Success)
        {
            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage(result.ErrorMessage ?? "Reject organisation verification failed.")
                    .SetCode(result.ErrorCode ?? OrganisationVerificationErrorCodes.ValidationFailed)
                    .Build());
        }

        CommercialFingerprintStatus? fingerprint = null;
        if (result.CommercialFingerprint is not null)
        {
            fingerprint = new CommercialFingerprintStatus(
                result.CommercialFingerprint.HasFingerprint,
                result.CommercialFingerprint.FingerprintHex,
                result.CommercialFingerprint.VerifiedIdentifierCount);
        }

        return new OrganisationVerificationDecisionPayload
        {
            Success = result.Success,
            OrganisationId = result.OrganisationId,
            Status = result.Status,
            Reason = result.Reason,
            CommercialFingerprint = fingerprint
        };
    }
    private async Task<(Guid Caller, Guid Organisation)> AdminJobScopeAsync(IndiaWorks.Api.GraphQL.E13.Types.JobModerationDecisionInput input,
        IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository jobs, CancellationToken ct)
    {
        var caller = IndiaWorks.Api.Security.AuthenticatedCaller.RequireAdmin(_httpContextAccessor, input.CallerUserAccountId);
        var job = await jobs.GetByIdAsync(input.JobPostingId, ct);
        if (job is null) throw new GraphQLException(ErrorBuilder.New().SetCode("JOB_POSTING_NOT_FOUND").SetMessage("Job not found.").Build());
        if (input.OrganisationId.HasValue && input.OrganisationId.Value != job.OrganisationId)
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Target organisation does not match this job.").Build());
        return (caller, job.OrganisationId);
    }

}

