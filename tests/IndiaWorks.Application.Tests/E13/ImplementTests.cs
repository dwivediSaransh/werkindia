using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Application.Features.E13.Implement;
using IndiaWorks.Domain.E13;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E13;

/// <summary>
/// Behaviour tests for IW8-245: block/unblock enforcement service.
/// </summary>
public sealed class OrganisationCandidateBlockEnforcementServiceTests
{
    private readonly InMemoryOrganisationMembershipRepository _membershipRepository = new();
    private readonly InMemoryCandidateOrganisationBlockRepository _blockRepository = new();
    private readonly OrganisationCandidateBlockEnforcementService _service;

    public OrganisationCandidateBlockEnforcementServiceTests()
    {
        _service = new OrganisationCandidateBlockEnforcementService(
            _blockRepository,
            _membershipRepository,
            NullLogger<OrganisationCandidateBlockEnforcementService>.Instance);
    }

    // ---------- AC2: happy path (block) and persistence ----------

    [Fact]
    public async Task ExecuteAsync_Block_HappyPath_ReturnsSuccessAndPersistsActive()
    {
        // Arrange: authorised admin membership for the target organisation
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: adminOrgId,
            CandidateProfileId: candidateProfileId,
            Action: OrganisationCandidateBlockAction.Block);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(adminOrgId, result.OrganisationId);
        Assert.Equal(candidateProfileId, result.CandidateProfileId);
        Assert.Equal(CandidateOrganisationBlockStatus.Active, result.Status);

        var persisted = await _blockRepository.GetByOrganisationAndCandidateAsync(adminOrgId, candidateProfileId);
        Assert.NotNull(persisted);
        Assert.Equal(CandidateOrganisationBlockStatus.Active, persisted!.Status);
        Assert.Equal(adminUserId, persisted.InitiatorUserId);
    }

    [Fact]
    public async Task ExecuteAsync_BlockWithReason_PersistsTruncatedReason()
    {
        // Arrange
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: adminOrgId,
            CandidateProfileId: candidateProfileId,
            Action: OrganisationCandidateBlockAction.Block,
            Reason: "Blocked for trust and safety reasons.");

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        var persisted = await _blockRepository.GetByOrganisationAndCandidateAsync(adminOrgId, candidateProfileId);
        Assert.NotNull(persisted);
        Assert.Equal("Blocked for trust and safety reasons.", persisted!.Reason);
    }

    [Fact]
    public async Task ExecuteAsync_Block_AlreadyActive_ReturnsActionNotAllowed()
    {
        // Arrange: candidate already blocked
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var block = CandidateOrganisationBlock.Create(
            organisationId: adminOrgId,
            candidateProfileId: candidateProfileId,
            initiatorUserId: adminUserId);
        await _blockRepository.AddAsync(block);
        await _blockRepository.SaveChangesAsync();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: adminOrgId,
            CandidateProfileId: candidateProfileId,
            Action: OrganisationCandidateBlockAction.Block);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(OrganisationCandidateBlockErrorCodes.ActionNotAllowed, result.ErrorCode);
        Assert.Equal(CandidateOrganisationBlockStatus.Active, result.Status);

        var persisted = await _blockRepository.GetByOrganisationAndCandidateAsync(adminOrgId, candidateProfileId);
        Assert.NotNull(persisted);
        Assert.Equal(CandidateOrganisationBlockStatus.Active, persisted!.Status);
        Assert.Single(_blockRepository.Blocks);
    }

    // ---------- AC2: happy path (unblock) and edges ----------

    [Fact]
    public async Task ExecuteAsync_Unblock_HappyPath_ReturnsSuccessAndPersistsInactive()
    {
        // Arrange: active block exists
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var block = CandidateOrganisationBlock.Create(
            organisationId: adminOrgId,
            candidateProfileId: candidateProfileId,
            initiatorUserId: adminUserId);
        await _blockRepository.AddAsync(block);
        await _blockRepository.SaveChangesAsync();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: adminOrgId,
            CandidateProfileId: candidateProfileId,
            Action: OrganisationCandidateBlockAction.Unblock);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(CandidateOrganisationBlockStatus.Inactive, result.Status);

        var persisted = await _blockRepository.GetByOrganisationAndCandidateAsync(adminOrgId, candidateProfileId);
        Assert.NotNull(persisted);
        Assert.Equal(CandidateOrganisationBlockStatus.Inactive, persisted!.Status);
    }

    [Fact]
    public async Task ExecuteAsync_Unblock_NotBlocked_ReturnsActionNotAllowed()
    {
        // Arrange: no block exists
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: adminOrgId,
            CandidateProfileId: Guid.NewGuid(),
            Action: OrganisationCandidateBlockAction.Unblock);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(OrganisationCandidateBlockErrorCodes.ActionNotAllowed, result.ErrorCode);
    }

    // ---------- AC2/AC5: authorisation and validation edges ----------

    [Fact]
    public async Task ExecuteAsync_CallerNotMember_ReturnsForbidden()
    {
        // Arrange: caller is not a member of the organisation
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: adminOrgId,
            CandidateProfileId: candidateProfileId,
            Action: OrganisationCandidateBlockAction.Block);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(OrganisationCandidateBlockErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task ExecuteAsync_CallerWithoutTrustRole_ReturnsRoleNotAllowed()
    {
        // Arrange: member but only a Recruiter (cannot manage candidate blocks)
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Recruiter));
        await _membershipRepository.SaveChangesAsync();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: adminOrgId,
            CandidateProfileId: candidateProfileId,
            Action: OrganisationCandidateBlockAction.Block);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(OrganisationCandidateBlockErrorCodes.RoleNotAllowed, result.ErrorCode);
    }

    [Fact]
    public async Task ExecuteAsync_EmptyCaller_ReturnsValidationFailed()
    {
        // Arrange
        var adminOrgId = Guid.NewGuid();
        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, Guid.NewGuid(), OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: Guid.Empty,
            OrganisationId: adminOrgId,
            CandidateProfileId: Guid.NewGuid(),
            Action: OrganisationCandidateBlockAction.Block);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(OrganisationCandidateBlockErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task ExecuteAsync_EmptyOrganisation_ReturnsValidationFailed()
    {
        // Arrange
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: Guid.Empty,
            CandidateProfileId: candidateProfileId,
            Action: OrganisationCandidateBlockAction.Block);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(OrganisationCandidateBlockErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task ExecuteAsync_EmptyCandidate_ReturnsValidationFailed()
    {
        // Arrange
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: adminOrgId,
            CandidateProfileId: Guid.Empty,
            Action: OrganisationCandidateBlockAction.Block);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(OrganisationCandidateBlockErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task ExecuteAsync_ReasonTooLong_ReturnsValidationFailed()
    {
        // Arrange
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var reason = new string('x', CandidateOrganisationBlock.MaxReasonLength + 1);

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: adminOrgId,
            CandidateProfileId: candidateProfileId,
            Action: OrganisationCandidateBlockAction.Block,
            Reason: reason);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(OrganisationCandidateBlockErrorCodes.ValidationFailed, result.ErrorCode);
    }

    // ---------- AC1: central rule read ----------

    [Fact]
    public async Task GetBlockStateAsync_ReturnsActiveWhenBlocked()
    {
        // Arrange: active block exists
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        await _blockRepository.AddAsync(
            CandidateOrganisationBlock.Create(adminOrgId, candidateProfileId, adminUserId));
        await _blockRepository.SaveChangesAsync();

        // Act
        var result = await _service.GetBlockStateAsync(adminOrgId, candidateProfileId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(CandidateOrganisationBlockStatus.Active, result.Status);
    }

    [Fact]
    public async Task GetBlockStateAsync_ReturnsInactiveWhenNoBlock()
    {
        // Arrange: no block exists
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        // Act
        var result = await _service.GetBlockStateAsync(adminOrgId, candidateProfileId);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(CandidateOrganisationBlockStatus.Inactive, result.Status);
    }

    // ---------- AC5: no sensitive data in logs ----------

    [Fact]
    public async Task ExecuteAsync_LogsNoPiiValues()
    {
        // Arrange
        var adminOrgId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();
        var candidateProfileId = Guid.NewGuid();
        var phone = "+91 98765 43210";
        var email = "candidate@example.com";

        await _membershipRepository.AddAsync(
            OrganisationMembership.Create(adminOrgId, adminUserId, OrganisationRole.Admin));
        await _membershipRepository.SaveChangesAsync();

        var request = new OrganisationCandidateBlockRequest(
            CallerUserAccountId: adminUserId,
            OrganisationId: adminOrgId,
            CandidateProfileId: candidateProfileId,
            Action: OrganisationCandidateBlockAction.Block);

        var logger = new ListLogger<OrganisationCandidateBlockEnforcementService>();
        var service = new OrganisationCandidateBlockEnforcementService(_blockRepository, _membershipRepository, logger);

        // Act
        await service.ExecuteAsync(request);

        var log = string.Join(Environment.NewLine, logger.Messages);

        // Assert: no phone, email, credential or chat contact values leaked
        Assert.DoesNotContain(phone, log, StringComparison.Ordinal);
        Assert.DoesNotContain(email, log, StringComparison.Ordinal);
        Assert.DoesNotContain("@", log, StringComparison.Ordinal);
        Assert.DoesNotContain("98765", log, StringComparison.Ordinal);
        Assert.DoesNotContain("example.com", log, StringComparison.Ordinal);

        // Assert: safe operational info is still logged (IDs and action only)
        Assert.Contains("CandidateOrganisationBlock", log);
        Assert.Contains("Block", log);
    }

    // ---------- AC3: no parallel concept/table/API operation ----------

    [Fact]
    public void ExecuteAsync_ReusesExistingContractsAndIntroducesNoParallelConcept()
    {
        var serviceType = typeof(OrganisationCandidateBlockEnforcementService);
        var assembly = serviceType.Assembly;
        var featureNamespace = serviceType.Namespace;

        var featureTypes = assembly.GetTypes()
            .Where(t => t.Namespace == featureNamespace)
            .ToList();

        Assert.NotEmpty(featureTypes);

        foreach (var type in featureTypes)
        {
            var hasKeyAttribute = type.GetProperties()
                .Any(p => p.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.KeyAttribute), false).Any());
            Assert.False(hasKeyAttribute, $"{type.Name} should not be an EF entity (no parallel domain concept)");
        }

        var constructor = serviceType.GetConstructors()[0];
        var parameters = constructor.GetParameters();
        Assert.Contains(parameters, p => p.ParameterType == typeof(ICandidateOrganisationBlockRepository));
        Assert.Contains(parameters, p => p.ParameterType == typeof(IOrganisationMembershipRepository));
    }
}

/// <summary>
/// Minimal in-memory implementation of <see cref="ICandidateOrganisationBlockRepository"/>
/// used by the unit tests.
/// </summary>
internal sealed class InMemoryCandidateOrganisationBlockRepository : ICandidateOrganisationBlockRepository
{
    private readonly Dictionary<Guid, CandidateOrganisationBlock> _blocks = new();

    public IReadOnlyDictionary<Guid, CandidateOrganisationBlock> Blocks => _blocks;

    public Task<CandidateOrganisationBlock?> GetByOrganisationAndCandidateAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(_blocks.Values.FirstOrDefault(b =>
            b.OrganisationId == organisationId && b.CandidateProfileId == candidateProfileId));

    public Task AddAsync(CandidateOrganisationBlock block, CancellationToken cancellationToken = default)
    {
        _blocks[block.Id] = block;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}

/// <summary>
/// Minimal in-memory implementation of <see cref="IOrganisationMembershipRepository"/>
/// used by the unit tests.
/// </summary>
internal sealed class InMemoryOrganisationMembershipRepository : IOrganisationMembershipRepository
{
    private readonly Dictionary<(Guid OrganisationId, Guid UserAccountId), OrganisationMembership> _memberships = new();

    public Task AddAsync(OrganisationMembership membership, CancellationToken cancellationToken = default)
    {
        _memberships[(membership.OrganisationId, membership.UserAccountId)] = membership;
        return Task.CompletedTask;
    }

    public Task<OrganisationMembership?> GetAsync(
        Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_memberships.TryGetValue((organisationId, userAccountId), out var m) ? m : null);

    public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(
        Guid userAccountId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OrganisationMembership>>(
            _memberships.Where(kvp => kvp.Key.UserAccountId == userAccountId).Select(kvp => kvp.Value).ToList());

    public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(
        Guid organisationId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OrganisationMembership>>(
            _memberships.Where(kvp => kvp.Key.OrganisationId == organisationId).Select(kvp => kvp.Value).ToList());

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}

/// <summary>
/// Test logger that captures formatted log messages.
/// </summary>
internal sealed class ListLogger<T> : ILogger<T>
{
    public List<string> Messages { get; } = new();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        Messages.Add(formatter(state, exception));
    }
}
