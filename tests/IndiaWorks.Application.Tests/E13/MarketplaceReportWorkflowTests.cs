using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E13.MarketplaceReport;
using IndiaWorks.Domain.E05;
using Xunit;

namespace IndiaWorks.Application.Tests.E13;

public sealed class MarketplaceReportWorkflowTests
{
    private readonly InMemoryMarketplaceReportStore _store = new();
    private readonly FakeJobRepo _jobRepo = new();
    private readonly ListLogger<MarketplaceReportWorkflowService> _logger = new();
    private readonly MarketplaceReportWorkflowService _service;
    private static readonly Guid ValidJobId = Guid.NewGuid();

    public MarketplaceReportWorkflowTests()
    {
        var job = JobPosting.Create(
            organisationId: Guid.NewGuid(),
            title: "Security Guard",
            description: "Shift duty",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 1,
            urgency: Urgency.Normal,
            expiresAt: null);
        typeof(JobPosting).GetProperty("Id")?.SetValue(job, ValidJobId);
        _jobRepo.Add(job);

        _service = new MarketplaceReportWorkflowService(
            _store,
            _jobRepo,
            _logger);
    }

    [Fact]
    public async Task SubmitReport_ValidJobReport_SucceedsAndPersists()
    {
        var request = new MarketplaceReportRequest(
            TargetType: "JobPosting",
            TargetId: ValidJobId.ToString(),
            ReasonCode: "FRAUD",
            Details: "Demanded registration fee");

        var result = await _service.SubmitReportAsync(request);

        Assert.True(result.Success);
        Assert.False(string.IsNullOrWhiteSpace(result.ReportId));
        Assert.Equal("SUBMITTED", result.Status);

        var reportGuid = Guid.Parse(result.ReportId);
        var record = await _store.GetReportByIdAsync(reportGuid);
        Assert.NotNull(record);
        Assert.Equal("FRAUD", record.ReasonCode);
        Assert.Equal("Demanded registration fee", record.Details);
        Assert.Equal("SUBMITTED", record.Status);
    }

    [Fact]
    public async Task SubmitReport_EmptyTargetType_FailsValidation()
    {
        var request = new MarketplaceReportRequest(
            TargetType: "",
            TargetId: ValidJobId.ToString(),
            ReasonCode: "FRAUD");

        var result = await _service.SubmitReportAsync(request);

        Assert.False(result.Success);
        Assert.Equal(MarketplaceReportErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task SubmitReport_EmptyTargetId_FailsValidation()
    {
        var request = new MarketplaceReportRequest(
            TargetType: "JobPosting",
            TargetId: "",
            ReasonCode: "FRAUD");

        var result = await _service.SubmitReportAsync(request);

        Assert.False(result.Success);
        Assert.Equal(MarketplaceReportErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task SubmitReport_EmptyReasonCode_FailsValidation()
    {
        var request = new MarketplaceReportRequest(
            TargetType: "JobPosting",
            TargetId: ValidJobId.ToString(),
            ReasonCode: "   ");

        var result = await _service.SubmitReportAsync(request);

        Assert.False(result.Success);
        Assert.Equal(MarketplaceReportErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task SubmitReport_DetailsExceeds2000Chars_FailsValidation()
    {
        var request = new MarketplaceReportRequest(
            TargetType: "JobPosting",
            TargetId: ValidJobId.ToString(),
            ReasonCode: "FRAUD",
            Details: new string('x', 2001));

        var result = await _service.SubmitReportAsync(request);

        Assert.False(result.Success);
        Assert.Equal(MarketplaceReportErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task SubmitReport_InvalidJobGuid_FailsValidation()
    {
        var request = new MarketplaceReportRequest(
            TargetType: "JobPosting",
            TargetId: "not-a-valid-guid",
            ReasonCode: "FRAUD");

        var result = await _service.SubmitReportAsync(request);

        Assert.False(result.Success);
        Assert.Equal(MarketplaceReportErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.DoesNotContain(request.TargetId, Assert.Single(_logger.Messages));
    }

    [Fact]
    public async Task SubmitReport_UnsupportedTargetType_DoesNotEchoInput()
    {
        var request = new MarketplaceReportRequest("private-type-marker", ValidJobId.ToString(), "FRAUD");

        var result = await _service.SubmitReportAsync(request);

        Assert.False(result.Success);
        Assert.Equal(MarketplaceReportErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.DoesNotContain(request.TargetType, result.ErrorMessage);
        Assert.DoesNotContain(request.TargetType, Assert.Single(_logger.Messages));
    }

    [Fact]
    public async Task SubmitReport_NonExistentJob_ReturnsTargetNotFound()
    {
        var request = new MarketplaceReportRequest(
            TargetType: "JobPosting",
            TargetId: Guid.NewGuid().ToString(),
            ReasonCode: "FRAUD");

        var result = await _service.SubmitReportAsync(request);

        Assert.False(result.Success);
        Assert.Equal(MarketplaceReportErrorCodes.TargetNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task SubmitReport_OrganisationTarget_Succeeds()
    {
        var request = new MarketplaceReportRequest(
            TargetType: "Organisation",
            TargetId: Guid.NewGuid().ToString(),
            ReasonCode: "HARASSMENT",
            Details: "Employer sent abusive messages");

        var result = await _service.SubmitReportAsync(request);

        Assert.True(result.Success);
        Assert.Equal("SUBMITTED", result.Status);
        var log = Assert.Single(_logger.Messages);
        Assert.Contains(result.ReportId, log);
        Assert.DoesNotContain(request.TargetId, log);
        Assert.DoesNotContain(request.ReasonCode, log);
    }

    private sealed class FakeJobRepo : IJobPostingRepository
    {
        private readonly System.Collections.Generic.Dictionary<Guid, JobPosting> _jobs = new();

        public void Add(JobPosting job) => _jobs[job.Id] = job;

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _jobs[jobPosting.Id] = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _jobs.TryGetValue(id, out var job);
            return Task.FromResult(job);
        }

        public Task<System.Collections.Generic.IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(
            DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<System.Collections.Generic.IReadOnlyList<JobPosting>>(new System.Collections.Generic.List<JobPosting>(_jobs.Values));
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
