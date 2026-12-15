using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E13.Create;
using IndiaWorks.Domain.E02;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E13;

/// <summary>
/// Behaviour tests for IW8-248: admin authorization policy and audit wrapper.
/// </summary>
public sealed class AdminAuthorizationPolicyAndAuditWrapperTests
{
    private sealed class FakeAdminAuthorizationPolicy : IAdminAuthorizationPolicy
    {
        public AdminAuthorizationPolicyResult Result { get; set; } = AdminAuthorizationPolicyResult.Ok("authorized");

        public Task<AdminAuthorizationPolicyResult> AuthorizeAsync(
            AdminAuthorizationContext context,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Result);
    }

    private sealed class RecordingAction : IAdminPrivilegedAction
    {
        public string? Event { get; set; }

        public Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            Event = "Privileged action executed.";
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingAction : IAdminPrivilegedAction
    {
        public Task ExecuteAsync(CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("boom");
        }
    }

    private sealed class InMemoryAdminAuditStore : IAdminAuditStore
    {
        private readonly Dictionary<Guid, AdminAuditRecord> _records = new();

        public IReadOnlyDictionary<Guid, AdminAuditRecord> Records => _records;

        public Task RecordAsync(AdminAuditRecord record, CancellationToken cancellationToken = default)
        {
            _records[record.Id] = record;
            return Task.CompletedTask;
        }
    }

    private sealed class ListLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }

    private readonly Guid _actor = new("00000001000000000000000000000001");
    private readonly Guid _organisation = new("00000002000000000000000000000002");

    [Fact]
    public async Task HandleAsync_HappyPath_AuthorizedActor_ReturnsSuccessAndPersistsAudit()
    {
        var action = new RecordingAction();
        var request = new AdminAuthorizationPolicyAndAuditWrapperRequest(
            CallerUserAccountId: _actor,
            OrganisationId: _organisation,
            Reason: "Trust and safety review",
            CorrelationId: "corr-9f3a2c",
            Action: action);

        var store = new InMemoryAdminAuditStore();
        var wrapper = new AdminAuthorizationPolicyAndAuditWrapper(new FakeAdminAuthorizationPolicy(), store, NullLogger<AdminAuthorizationPolicyAndAuditWrapper>.Instance);

        var result = await wrapper.HandleAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Audit);
        Assert.Equal(_organisation, result.OrganisationId);
        Assert.Equal(_actor, result.ActorUserAccountId);
        Assert.Equal("Success", result.Audit.Outcome);
        Assert.Equal("Trust and safety review", result.Audit.Reason);
        Assert.Equal("corr-9f3a2c", result.Audit.CorrelationId);
        Assert.Null(result.Audit.ErrorCode);
        Assert.Null(result.Audit.ErrorMessage);
        Assert.Single(store.Records);
        Assert.True(store.Records.TryGetValue(result.Audit.Id, out var recorded));
        Assert.Equal("RecordingAction", recorded.Action);
        Assert.Equal(_actor, recorded.ActorUserAccountId);
        Assert.Equal(_organisation, recorded.OrganisationId);
        Assert.Equal("Trust and safety review", recorded.Reason);
        Assert.Equal("corr-9f3a2c", recorded.CorrelationId);
        Assert.Equal("Success", recorded.Outcome);
        Assert.Null(recorded.ErrorCode);
        Assert.Null(recorded.ErrorMessage);
    }

    [Fact]
    public async Task HandleAsync_AuthorizationDenied_ReturnsForbiddenAndPersistsAudit()
    {
        var policy = new FakeAdminAuthorizationPolicy
        {
            Result = AdminAuthorizationPolicyResult.Fail("FORBIDDEN", "ADMIN persona required: active Owner or Admin membership is required.")
        };
        var store = new InMemoryAdminAuditStore();
        var wrapper = new AdminAuthorizationPolicyAndAuditWrapper(policy, store, NullLogger<AdminAuthorizationPolicyAndAuditWrapper>.Instance);
        var request = new AdminAuthorizationPolicyAndAuditWrapperRequest(
            CallerUserAccountId: _actor,
            OrganisationId: _organisation,
            Reason: "Trust review",
            CorrelationId: "corr-2",
            Action: new RecordingAction());

        var result = await wrapper.HandleAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("FORBIDDEN", result.ErrorCode);
        Assert.NotNull(result.Audit);
        Assert.Equal("Failure", result.Audit.Outcome);
        Assert.Equal("ADMIN persona required: active Owner or Admin membership is required.", result.Audit.ErrorMessage);
        Assert.Single(store.Records);
    }

    [Fact]
    public async Task HandleAsync_AuthorizationDenied_RoleNotAllowed()
    {
        var policy = new FakeAdminAuthorizationPolicy
        {
            Result = AdminAuthorizationPolicyResult.Fail("ROLE_NOT_ALLOWED", "ADMIN persona required: Owner or Admin role is required.")
        };
        var store = new InMemoryAdminAuditStore();
        var wrapper = new AdminAuthorizationPolicyAndAuditWrapper(policy, store, NullLogger<AdminAuthorizationPolicyAndAuditWrapper>.Instance);
        var request = new AdminAuthorizationPolicyAndAuditWrapperRequest(
            CallerUserAccountId: _actor,
            OrganisationId: _organisation,
            Reason: "Trust review",
            CorrelationId: "corr-3",
            Action: new RecordingAction());

        var result = await wrapper.HandleAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("ROLE_NOT_ALLOWED", result.ErrorCode);
        Assert.NotNull(result.Audit);
        Assert.Equal("Failure", result.Audit.Outcome);
        Assert.Single(store.Records);
    }

    [Fact]
    public async Task HandleAsync_NonMember_ReturnsForbidden()
    {
        var policy = new FakeAdminAuthorizationPolicy
        {
            Result = AdminAuthorizationPolicyResult.Fail("FORBIDDEN", "ADMIN persona required: active Owner or Admin membership is required.")
        };
        var store = new InMemoryAdminAuditStore();
        var wrapper = new AdminAuthorizationPolicyAndAuditWrapper(policy, store, NullLogger<AdminAuthorizationPolicyAndAuditWrapper>.Instance);
        var request = new AdminAuthorizationPolicyAndAuditWrapperRequest(
            CallerUserAccountId: _actor,
            OrganisationId: _organisation,
            Reason: "Trust review",
            CorrelationId: "corr-4",
            Action: new RecordingAction());

        var result = await wrapper.HandleAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("FORBIDDEN", result.ErrorCode);
        Assert.NotNull(result.Audit);
        Assert.Equal("Failure", result.Audit.Outcome);
        Assert.Single(store.Records);
    }

    [Fact]
    public async Task HandleAsync_EmptyCaller_ReturnsValidationFailedAndRecordsNoAudit()
    {
        var store = new InMemoryAdminAuditStore();
        var wrapper = new AdminAuthorizationPolicyAndAuditWrapper(new FakeAdminAuthorizationPolicy(), store, NullLogger<AdminAuthorizationPolicyAndAuditWrapper>.Instance);
        var request = new AdminAuthorizationPolicyAndAuditWrapperRequest(
            CallerUserAccountId: Guid.Empty,
            OrganisationId: _organisation,
            Reason: "Trust review",
            CorrelationId: "corr-5",
            Action: new RecordingAction());

        var result = await wrapper.HandleAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("VALIDATION_FAILED", result.ErrorCode);
        Assert.Null(result.Audit);
        Assert.Empty(store.Records);
    }

    [Fact]
    public async Task HandleAsync_EmptyOrganisation_ReturnsValidationFailedAndRecordsNoAudit()
    {
        var store = new InMemoryAdminAuditStore();
        var wrapper = new AdminAuthorizationPolicyAndAuditWrapper(new FakeAdminAuthorizationPolicy(), store, NullLogger<AdminAuthorizationPolicyAndAuditWrapper>.Instance);
        var request = new AdminAuthorizationPolicyAndAuditWrapperRequest(
            CallerUserAccountId: _actor,
            OrganisationId: null,
            Reason: "Trust review",
            CorrelationId: "corr-6",
            Action: new RecordingAction());

        var result = await wrapper.HandleAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("VALIDATION_FAILED", result.ErrorCode);
        Assert.Null(result.Audit);
        Assert.Empty(store.Records);
    }

    [Fact]
    public async Task HandleAsync_LogsContainNoContactOrCredentialData()
    {
        var store = new InMemoryAdminAuditStore();
        var logger = new ListLogger<AdminAuthorizationPolicyAndAuditWrapper>();
        var wrapper = new AdminAuthorizationPolicyAndAuditWrapper(new FakeAdminAuthorizationPolicy(), store, logger);
        var request = new AdminAuthorizationPolicyAndAuditWrapperRequest(
            CallerUserAccountId: _actor,
            OrganisationId: _organisation,
            Reason: "Reason with phone +91 98765 43210 and email candidate@example.com",
            CorrelationId: "corr-7",
            Action: new RecordingAction());

        var result = await wrapper.HandleAsync(request);

        Assert.True(result.IsSuccess);
        var log = string.Join(Environment.NewLine, logger.Messages);
        Assert.DoesNotContain("+91 98765 43210", log);
        Assert.DoesNotContain("candidate@example.com", log);
        Assert.DoesNotContain("@", log);
        Assert.Contains("Admin privileged action", log);
    }

    [Fact]
    public async Task HandleAsync_ActionThrows_RecordsFailureAudit()
    {
        var policy = new FakeAdminAuthorizationPolicy { Result = AdminAuthorizationPolicyResult.Ok("authorized") };
        var store = new InMemoryAdminAuditStore();
        var wrapper = new AdminAuthorizationPolicyAndAuditWrapper(policy, store, NullLogger<AdminAuthorizationPolicyAndAuditWrapper>.Instance);
        var request = new AdminAuthorizationPolicyAndAuditWrapperRequest(
            CallerUserAccountId: _actor,
            OrganisationId: _organisation,
            Reason: "Trust review",
            CorrelationId: "corr-8",
            Action: new ThrowingAction());

        var result = await wrapper.HandleAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("EXECUTION_FAILED", result.ErrorCode);
        Assert.NotNull(result.Audit);
        Assert.Equal("Failure", result.Audit.Outcome);
        Assert.Contains("InvalidOperationException", result.Audit.ErrorMessage!);
        Assert.Single(store.Records);
    }

    [Fact]
    public void FeatureTypesIntroduceNoParallelDomainConcept()
    {
        var assembly = typeof(AdminAuthorizationPolicyAndAuditWrapper).Assembly;
        var types = assembly.GetTypes().Where(t => t.Namespace == "IndiaWorks.Application.Features.E13.Create").ToList();

        Assert.NotEmpty(types);
        foreach (var type in types)
        {
            var hasKeyAttribute = type.GetProperties()
                .Any(p => p.GetCustomAttributes(typeof(KeyAttribute), false).Length > 0);
            Assert.False(hasKeyAttribute, $"{type.Name} must not be an EF entity (no parallel domain concept).");
        }
    }
}
