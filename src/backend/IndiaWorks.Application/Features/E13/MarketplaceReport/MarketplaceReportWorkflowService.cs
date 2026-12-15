using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E13.MarketplaceReport;

public sealed class MarketplaceReportWorkflowService : IMarketplaceReportWorkflowService
{
    private readonly IMarketplaceReportStore _store;
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly ILogger<MarketplaceReportWorkflowService> _logger;

    public MarketplaceReportWorkflowService(
        IMarketplaceReportStore store,
        IJobPostingRepository jobPostingRepository,
        ILogger<MarketplaceReportWorkflowService> logger)
    {
        _store = store;
        _jobPostingRepository = jobPostingRepository;
        _logger = logger;
    }

    public async Task<MarketplaceReportResult> SubmitReportAsync(
        MarketplaceReportRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validation
        if (string.IsNullOrWhiteSpace(request.TargetType))
        {
            _logger.LogWarning("Marketplace report rejected: TargetType is required.");
            return MarketplaceReportResult.Fail(
                MarketplaceReportErrorCodes.ValidationFailed,
                "TargetType is required.");
        }

        if (string.IsNullOrWhiteSpace(request.TargetId))
        {
            _logger.LogWarning("Marketplace report rejected: TargetId is required.");
            return MarketplaceReportResult.Fail(
                MarketplaceReportErrorCodes.ValidationFailed,
                "TargetId is required.");
        }

        if (string.IsNullOrWhiteSpace(request.ReasonCode))
        {
            _logger.LogWarning("Marketplace report rejected: ReasonCode is required.");
            return MarketplaceReportResult.Fail(
                MarketplaceReportErrorCodes.ValidationFailed,
                "ReasonCode is required.");
        }

        if (request.Details != null && request.Details.Length > 2000)
        {
            _logger.LogWarning("Marketplace report rejected: Details exceed max length of 2000.");
            return MarketplaceReportResult.Fail(
                MarketplaceReportErrorCodes.ValidationFailed,
                "Details must not exceed 2000 characters.");
        }

        // 2. Validate target existence
        var normalizedTargetType = request.TargetType.Trim().ToUpperInvariant();
        if (normalizedTargetType is "JOB" or "JOBPOSTING")
        {
            if (!Guid.TryParse(request.TargetId, out var jobGuid))
            {
                _logger.LogWarning("Marketplace report rejected: TargetId '{TargetId}' is not a valid GUID for job report.", request.TargetId);
                return MarketplaceReportResult.Fail(
                    MarketplaceReportErrorCodes.ValidationFailed,
                    "TargetId must be a valid GUID for job reports.");
            }

            var job = await _jobPostingRepository.GetByIdAsync(jobGuid, cancellationToken);
            if (job is null)
            {
                _logger.LogWarning("Marketplace report rejected: Job posting '{JobId}' not found.", jobGuid);
                return MarketplaceReportResult.Fail(
                    MarketplaceReportErrorCodes.TargetNotFound,
                    $"Job posting '{request.TargetId}' was not found.");
            }
        }
        else if (normalizedTargetType is not ("ORGANISATION" or "CANDIDATE" or "USER"))
        {
            _logger.LogWarning("Marketplace report rejected: Unsupported target type '{TargetType}'.", request.TargetType);
            return MarketplaceReportResult.Fail(
                MarketplaceReportErrorCodes.ValidationFailed,
                $"Unsupported target type '{request.TargetType}'.");
        }

        // 3. Create report record
        var reportId = Guid.NewGuid();
        var record = new MarketplaceReportRecord(
            Id: reportId,
            TargetType: request.TargetType,
            TargetId: request.TargetId,
            ReasonCode: request.ReasonCode.Trim().ToUpperInvariant(),
            Details: request.Details?.Trim(),
            Status: MarketplaceReportStatuses.Submitted,
            CreatedAtUtc: DateTime.UtcNow,
            ReporterUserId: request.ReporterUserId);

        await _store.SaveReportAsync(record, cancellationToken);

        _logger.LogInformation(
            "Marketplace report created with Id {ReportId} for TargetType {TargetType} TargetId {TargetId} ReasonCode {ReasonCode}",
            record.Id,
            record.TargetType,
            record.TargetId,
            record.ReasonCode);

        return MarketplaceReportResult.Ok(record.Id.ToString(), record.Status);
    }
}
