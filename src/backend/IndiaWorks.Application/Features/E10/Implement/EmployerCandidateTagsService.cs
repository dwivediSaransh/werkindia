using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E10.Implement;

public sealed class EmployerCandidateTagsService : IEmployerCandidateTagsService
{
    private readonly IEmployerCandidateTagsRepository _repository;
    private readonly ILogger<EmployerCandidateTagsService> _logger;

    public EmployerCandidateTagsService(
        IEmployerCandidateTagsRepository repository,
        ILogger<EmployerCandidateTagsService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<CreateEmployerCandidateTagResult> CreateTagAsync(
        CreateEmployerCandidateTagRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
        {
            return CreateEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.ValidationFailed,
                "OrganisationId cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return CreateEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.ValidationFailed,
                "Tag name cannot be empty or whitespace.");
        }

        var trimmedName = request.Name.Trim();
        if (trimmedName.Length > EmployerCandidateTag.MaxNameLength)
        {
            return CreateEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.ValidationFailed,
                $"Tag name exceeds maximum length of {EmployerCandidateTag.MaxNameLength} characters.");
        }

        if (request.CallerUserId.HasValue && request.CallerUserId.Value != Guid.Empty)
        {
            var callerMembership = await _repository.GetMembershipAsync(
                request.OrganisationId,
                request.CallerUserId.Value,
                ct);

            if (callerMembership == null || callerMembership.Status != MembershipStatus.Active || !callerMembership.CanManageJobs())
            {
                _logger.LogWarning(
                    "Forbidden: Caller {CallerId} lacks permission to manage tags in organisation {OrganisationId}.",
                    request.CallerUserId.Value,
                    request.OrganisationId);

                return CreateEmployerCandidateTagResult.Fail(
                    EmployerCandidateTagsErrorCodes.Forbidden,
                    "Caller lacks permission to create candidate tags in this organisation.");
            }
        }

        // Idempotency: return existing tag if one with the same name already exists in this organisation
        var existingTag = await _repository.GetTagByNameAsync(request.OrganisationId, trimmedName, ct);
        if (existingTag != null)
        {
            return CreateEmployerCandidateTagResult.Success(new EmployerCandidateTagDto(
                existingTag.Id,
                existingTag.OrganisationId,
                existingTag.Name,
                existingTag.CreatedAt));
        }

        var tag = EmployerCandidateTag.Create(request.OrganisationId, trimmedName);
        await _repository.SaveTagAsync(tag, ct);

        _logger.LogInformation(
            "Created candidate tag {TagId} '{TagName}' in organisation {OrganisationId}.",
            tag.Id,
            tag.Name,
            tag.OrganisationId);

        return CreateEmployerCandidateTagResult.Success(new EmployerCandidateTagDto(
            tag.Id,
            tag.OrganisationId,
            tag.Name,
            tag.CreatedAt));
    }

    public async Task<AssignEmployerCandidateTagResult> AssignTagAsync(
        AssignEmployerCandidateTagRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.TagId == Guid.Empty)
        {
            return AssignEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.ValidationFailed,
                "TagId cannot be empty.");
        }

        if (request.AssignedByUserAccountId == Guid.Empty)
        {
            return AssignEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.ValidationFailed,
                "AssignedByUserAccountId cannot be empty.");
        }

        var relationship = await ResolveRelationshipAsync(
            request.RelationshipId,
            request.OrganisationId,
            request.CandidateProfileId,
            ct);

        if (relationship == null)
        {
            return AssignEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.RelationshipNotFound,
                "Employer candidate relationship was not found.");
        }

        if (relationship.BlockedAt.HasValue)
        {
            _logger.LogWarning(
                "Cannot assign tag to blocked candidate relationship {RelationshipId}.",
                relationship.Id);

            return AssignEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.CandidateBlocked,
                "Cannot assign tag to a blocked candidate relationship.");
        }

        var tag = await _repository.GetTagByIdAsync(request.TagId, ct);
        if (tag == null)
        {
            return AssignEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.TagNotFound,
                $"Tag '{request.TagId}' was not found.");
        }

        if (tag.OrganisationId != relationship.OrganisationId)
        {
            _logger.LogWarning(
                "Forbidden: Tag {TagId} belongs to organisation {TagOrgId}, but relationship {RelationshipId} belongs to organisation {RelOrgId}.",
                tag.Id,
                tag.OrganisationId,
                relationship.Id,
                relationship.OrganisationId);

            return AssignEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.Forbidden,
                "Tag belongs to a different organisation.");
        }

        var userMembership = await _repository.GetMembershipAsync(
            relationship.OrganisationId,
            request.AssignedByUserAccountId,
            ct);

        if (userMembership == null || userMembership.Status != MembershipStatus.Active || !userMembership.CanManageJobs())
        {
            _logger.LogWarning(
                "Forbidden: Assigning user {UserId} lacks permission in organisation {OrganisationId}.",
                request.AssignedByUserAccountId,
                relationship.OrganisationId);

            return AssignEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.Forbidden,
                "User lacks permission to assign tags in this organisation.");
        }

        var assignment = relationship.AssignTag(tag.Id, request.AssignedByUserAccountId);
        await _repository.SaveRelationshipAssignmentAsync(relationship, assignment, ct);

        _logger.LogInformation(
            "Assigned tag {TagId} to candidate relationship {RelationshipId}.",
            tag.Id,
            relationship.Id);

        return AssignEmployerCandidateTagResult.Success(new EmployerCandidateTagAssignmentDto(
            relationship.Id,
            tag.Id,
            tag.Name,
            assignment.AssignedByUserAccountId,
            assignment.AssignedAt));
    }

    public async Task<UnassignEmployerCandidateTagResult> UnassignTagAsync(
        UnassignEmployerCandidateTagRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.TagId == Guid.Empty)
        {
            return UnassignEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.ValidationFailed,
                "TagId cannot be empty.");
        }

        var relationship = await ResolveRelationshipAsync(
            request.RelationshipId,
            request.OrganisationId,
            request.CandidateProfileId,
            ct);

        if (relationship == null)
        {
            return UnassignEmployerCandidateTagResult.Fail(
                EmployerCandidateTagsErrorCodes.RelationshipNotFound,
                "Employer candidate relationship was not found.");
        }

        if (request.CallerUserId.HasValue && request.CallerUserId.Value != Guid.Empty)
        {
            var callerMembership = await _repository.GetMembershipAsync(
                relationship.OrganisationId,
                request.CallerUserId.Value,
                ct);

            if (callerMembership == null || callerMembership.Status != MembershipStatus.Active || !callerMembership.CanManageJobs())
            {
                return UnassignEmployerCandidateTagResult.Fail(
                    EmployerCandidateTagsErrorCodes.Forbidden,
                    "Caller lacks permission to unassign tags in this organisation.");
            }
        }

        relationship.RemoveTag(request.TagId);
        await _repository.RemoveRelationshipAssignmentAsync(relationship, request.TagId, ct);

        _logger.LogInformation(
            "Removed tag {TagId} from candidate relationship {RelationshipId}.",
            request.TagId,
            relationship.Id);

        return UnassignEmployerCandidateTagResult.Success();
    }

    public async Task<ListEmployerCandidateTagsResult> ListTagsAsync(
        ListEmployerCandidateTagsRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
        {
            return ListEmployerCandidateTagsResult.Fail(
                EmployerCandidateTagsErrorCodes.ValidationFailed,
                "OrganisationId cannot be empty.");
        }

        if (request.CallerUserId.HasValue && request.CallerUserId.Value != Guid.Empty)
        {
            var callerMembership = await _repository.GetMembershipAsync(
                request.OrganisationId,
                request.CallerUserId.Value,
                ct);

            if (callerMembership == null || callerMembership.Status != MembershipStatus.Active)
            {
                return ListEmployerCandidateTagsResult.Fail(
                    EmployerCandidateTagsErrorCodes.Forbidden,
                    "Caller is not an active member of this organisation.");
            }
        }

        var tags = await _repository.GetTagsByOrganisationAsync(request.OrganisationId, ct);

        var dtoList = tags
            .OrderBy(t => t.Name)
            .Select(t => new EmployerCandidateTagDto(
                t.Id,
                t.OrganisationId,
                t.Name,
                t.CreatedAt))
            .ToList();

        return ListEmployerCandidateTagsResult.Success(dtoList);
    }

    private async Task<EmployerCandidateRelationship?> ResolveRelationshipAsync(
        Guid? relationshipId,
        Guid? organisationId,
        Guid? candidateProfileId,
        CancellationToken ct)
    {
        if (relationshipId.HasValue && relationshipId.Value != Guid.Empty)
        {
            return await _repository.GetRelationshipByIdAsync(relationshipId.Value, ct);
        }

        if (organisationId.HasValue && organisationId.Value != Guid.Empty &&
            candidateProfileId.HasValue && candidateProfileId.Value != Guid.Empty)
        {
            return await _repository.GetRelationshipAsync(organisationId.Value, candidateProfileId.Value, ct);
        }

        return null;
    }
}
