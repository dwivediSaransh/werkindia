using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E11.Types;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Application.Features.E11.Add;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E09;
using IndiaWorks.Domain.E10;
using IndiaWorks.Domain.E11;
using Microsoft.AspNetCore.Http;

namespace IndiaWorks.Api.GraphQL.E11;

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class ImplementMutations
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IOrganisationCandidateUnlockRepository _organisationCandidateUnlockRepository;
    private readonly IOrganisationRepository _organisationRepository;
    private readonly ICandidateBlockedEmployerProvider _candidateBlockedEmployerProvider;
    private readonly ICandidateApplicationRepository _candidateApplicationRepository;
    private readonly IJobContactPolicyRepository _jobContactPolicyRepository;
    private readonly IJobApplicantsQueryRepository _jobApplicantsQueryRepository;
    private readonly ICandidateCredentialAssetPrivacyWriteRepository _candidatePrivacyRepository;

    public ImplementMutations(
        IHttpContextAccessor httpContextAccessor,
        IOrganisationCandidateUnlockRepository organisationCandidateUnlockRepository,
        IOrganisationRepository organisationRepository,
        ICandidateBlockedEmployerProvider candidateBlockedEmployerProvider,
        ICandidateApplicationRepository candidateApplicationRepository,
        IJobContactPolicyRepository jobContactPolicyRepository,
        IJobApplicantsQueryRepository jobApplicantsQueryRepository,
        ICandidateCredentialAssetPrivacyWriteRepository candidatePrivacyRepository)
    {
        _httpContextAccessor = httpContextAccessor ?? throw new ArgumentNullException(nameof(httpContextAccessor));
        _organisationCandidateUnlockRepository = organisationCandidateUnlockRepository ?? throw new ArgumentNullException(nameof(organisationCandidateUnlockRepository));
        _organisationRepository = organisationRepository ?? throw new ArgumentNullException(nameof(organisationRepository));
        _candidateBlockedEmployerProvider = candidateBlockedEmployerProvider ?? throw new ArgumentNullException(nameof(candidateBlockedEmployerProvider));
        _candidateApplicationRepository = candidateApplicationRepository ?? throw new ArgumentNullException(nameof(candidateApplicationRepository));
        _jobContactPolicyRepository = jobContactPolicyRepository ?? throw new ArgumentNullException(nameof(jobContactPolicyRepository));
        _jobApplicantsQueryRepository = jobApplicantsQueryRepository ?? throw new ArgumentNullException(nameof(jobApplicantsQueryRepository));
        _candidatePrivacyRepository = candidatePrivacyRepository ?? throw new ArgumentNullException(nameof(candidatePrivacyRepository));
    }

    [GraphQLDescription("Reveals candidate contact information after verifying privacy/block pass, existing profile unlock and configured CONTACT_REVEAL entitlement.")]
    public async Task<RevealCandidateContactPayload> RevealCandidateContact(
        RevealCandidateContactInput input,
        [Service] EntitlementEvaluator entitlementEvaluator,
        [Service] CandidateContactRevealAccessService accessService,
        CancellationToken cancellationToken)
    {
        // Resolve authenticated actor/context
        var callerUserId = ResolveCallerUserId();
        if (callerUserId == Guid.Empty && input.CallerUserAccountId.HasValue)
        {
            callerUserId = input.CallerUserAccountId.Value;
        }

        if (callerUserId == Guid.Empty)
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "Unauthenticated or missing caller user account identifier.",
            };
        }

        // Validate input
        if (input.OrganisationId == Guid.Empty)
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "OrganisationId must not be empty.",
            };
        }

        if (input.CandidateProfileId == Guid.Empty)
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "CandidateProfileId must not be empty.",
            };
        }

        if (string.IsNullOrWhiteSpace(input.IdempotencyKey) ||
            input.IdempotencyKey.Trim().Length > CandidateContactReveal.MaxIdempotencyKeyLength)
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "IdempotencyKey is required and must be at most 120 characters.",
            };
        }

        // Check CONTACT_REVEAL entitlement using central entitlement evaluator
        var entitlementRequest = new EvaluateEntitlementRequest(
            input.OrganisationId,
            "CONTACT_REVEALS");
        var entitlementResult = await entitlementEvaluator.EvaluateAsync(entitlementRequest, cancellationToken);
        if (!entitlementResult.IsSuccess)
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = entitlementResult.ErrorCode ?? "FORBIDDEN",
                ErrorMessage = entitlementResult.ErrorMessage ?? "Entitlement not enabled on current plan.",
            };
        }

        // Fetch candidate profile and consents from repository aggregate
        var aggregate = await _candidatePrivacyRepository.GetByIdAsync(input.CandidateProfileId, cancellationToken);
        if (aggregate == null || aggregate.Profile == null)
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = CandidateContactRevealErrorCodes.ContactNotAvailable,
                ErrorMessage = "Candidate profile is not available.",
            };
        }

        var candidateProfile = aggregate.Profile;
        var candidateConsent = aggregate.Consents.FirstOrDefault(c => c.Purpose == CandidateConsentPurpose.EmployerContact);

        if (candidateConsent == null)
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                ErrorMessage = "Candidate has not granted active EmployerContact consent.",
            };
        }

        var nowUtc = DateTime.UtcNow;
        if (!candidateConsent.IsGrantedFor("2026-10", nowUtc))
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                ErrorMessage = "Candidate has not granted active EmployerContact consent.",
            };
        }

        // Fetch candidate unlock
        var candidateUnlock = await _organisationCandidateUnlockRepository.GetByOrganisationAndCandidateAsync(
            input.OrganisationId,
            input.CandidateProfileId,
            cancellationToken);

        if (candidateUnlock == null)
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                ErrorMessage = "Candidate profile must be unlocked by the organisation before contact can be revealed.",
            };
        }

        // Check organisation membership
        var isAuthorisedOrganisationMember = await _organisationRepository.IsUserOrganisationMemberAsync(
            input.OrganisationId,
            callerUserId,
            cancellationToken);

        if (!isAuthorisedOrganisationMember)
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = CandidateContactRevealErrorCodes.Forbidden,
                ErrorMessage = "Caller is not an authorised member of the organisation.",
            };
        }

        // Check block status
        var isBlocked = await _candidateBlockedEmployerProvider.IsEmployerBlockedAsync(
            input.CandidateProfileId,
            input.OrganisationId,
            cancellationToken);

        if (isBlocked)
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                ErrorMessage = "Contact reveal is blocked between candidate and organisation.",
            };
        }

        // Check if candidate has applied to the job (if jobPostingId provided)
        bool hasCandidateApplied = false;
        if (input.JobPostingId.HasValue)
        {
            hasCandidateApplied = await _candidateApplicationRepository.HasAppliedAsync(
                input.CandidateProfileId,
                input.JobPostingId.Value,
                cancellationToken);
        }

        // Check contact window (if jobPostingId provided)
        bool isOutsideContactWindow = false;
        if (input.JobPostingId.HasValue)
        {
            var contactWindow = await _jobContactPolicyRepository.GetContactWindowAsync(
                input.JobPostingId.Value,
                cancellationToken);

            if (contactWindow != null && contactWindow.WindowStartTime.HasValue && contactWindow.WindowEndTime.HasValue)
            {
                var currentTime = TimeOnly.FromDateTime(nowUtc);
                var start = contactWindow.WindowStartTime.Value;
                var end = contactWindow.WindowEndTime.Value;
                bool isInsideWindow = start <= end
                    ? currentTime >= start && currentTime <= end
                    : currentTime >= start || currentTime <= end;

                isOutsideContactWindow = !isInsideWindow;
            }
        }

        // Check contact availability
        bool isContactAvailable = false;
        var userContactDetails = await _jobApplicantsQueryRepository.GetUserContactDetailsAsync(
            new[] { candidateProfile.UserAccountId },
            cancellationToken);

        if (userContactDetails.TryGetValue(candidateProfile.UserAccountId, out var contact))
        {
            if (!string.IsNullOrWhiteSpace(contact.Phone) || !string.IsNullOrWhiteSpace(contact.Email))
            {
                isContactAvailable = true;
            }
        }

        // Determine if paid contact reveal is entitled
        bool isPaidContactRevealEntitled = entitlementResult.IsSuccess && (entitlementResult.Decision == "ALLOW" || entitlementResult.Remaining > 0);

        // Build the access request
        var accessRequest = new CandidateContactRevealAccessRequest(
            OrganisationId: input.OrganisationId,
            EmployerUserAccountId: callerUserId,
            CandidateProfileId: input.CandidateProfileId,
            IdempotencyKey: input.IdempotencyKey.Trim(),
            CandidateProfile: candidateProfile,
            EmployerContactConsent: candidateConsent,
            CandidateUnlock: candidateUnlock,
            JobPostingId: input.JobPostingId,
            IsAuthorizedOrganisationMember: isAuthorisedOrganisationMember,
            IsBlocked: isBlocked,
            HasCandidateApplied: hasCandidateApplied,
            IsOutsideContactWindow: isOutsideContactWindow,
            IsContactAvailable: isContactAvailable,
            IsPaidContactRevealEntitled: isPaidContactRevealEntitled
        );

        // Execute the access service
        var accessResult = await accessService.RevealContactAsync(accessRequest, cancellationToken);

        if (accessResult.IsAllowed)
        {
            return new RevealCandidateContactPayload
            {
                Success = true,
                Reveal = accessResult.Reveal,
                WasAlreadyRevealed = accessResult.WasAlreadyRevealed,
            };
        }
        else
        {
            return new RevealCandidateContactPayload
            {
                Success = false,
                ErrorCode = accessResult.ErrorCode ?? CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                ErrorMessage = accessResult.ErrorMessage ?? "Contact reveal is not allowed.",
            };
        }
    }

    private Guid ResolveCallerUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user is null) return Guid.Empty;

        var sub = user.FindFirstValue(ClaimTypes.NameIdentifier) ??
                  user.FindFirstValue("sub");

        if (Guid.TryParse(sub, out var guid))
        {
            return guid;
        }

        return Guid.Empty;
    }

    [GraphQLDescription(\"A test field to verify the mutation is being picked up.\")]
    public string TestField()
    {
        return \"test\";
    }
}
