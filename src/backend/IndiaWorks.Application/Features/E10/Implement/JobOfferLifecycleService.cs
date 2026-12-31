using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E10.Implement;

public sealed class JobOfferLifecycleService : IJobOfferLifecycleService
{
    private readonly IJobOfferLifecycleRepository _repository;
    private readonly ILogger<JobOfferLifecycleService> _logger;

    public JobOfferLifecycleService(
        IJobOfferLifecycleRepository repository,
        ILogger<JobOfferLifecycleService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<JobOfferResult> CreateOfferAsync(
        CreateJobOfferRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (request.ApplicationId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "ApplicationId cannot be empty.");

        if (request.CreatedByUserAccountId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "CreatedByUserAccountId cannot be empty.");

        // Authorize caller membership
        var isMember = await _repository.IsUserOrganisationMemberAsync(request.OrganisationId, request.CreatedByUserAccountId, ct);
        if (!isMember)
        {
            _logger.LogWarning("Forbidden: User {UserId} is not an authorized member of organisation {OrgId}.",
                request.CreatedByUserAccountId, request.OrganisationId);
            return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
        }

        // Tenancy check: application belongs to organisation
        var application = await _repository.GetApplicationWithJobAsync(request.ApplicationId, ct);
        if (application == null)
            return JobOfferResult.Fail(JobOfferErrorCodes.NotFound, $"Application '{request.ApplicationId}' was not found.");

        if (application.JobPosting == null || application.JobPosting.OrganisationId != request.OrganisationId)
        {
            _logger.LogWarning("Forbidden: Application {AppId} does not belong to organisation {OrgId}.",
                request.ApplicationId, request.OrganisationId);
            return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "Application does not belong to the organisation.");
        }

        try
        {
            var offer = JobOffer.Create(
                candidateApplicationId: request.ApplicationId,
                organisationId: request.OrganisationId,
                createdByUserAccountId: request.CreatedByUserAccountId,
                offeredCompensationJson: request.OfferedCompensationJson,
                proposedStartDate: request.ProposedStartDate,
                expiresAt: request.ExpiresAt,
                notes: request.Notes,
                status: request.Status);

            await _repository.AddAsync(offer, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully created job offer {OfferId} for application {AppId}.",
                offer.Id, request.ApplicationId);

            return JobOfferResult.Ok(JobOfferDto.FromDomain(offer));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Validation error while creating offer for application {AppId}.", request.ApplicationId);
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, ex.Message);
        }
    }

    public async Task<JobOfferResult> SendOfferAsync(
        SendJobOfferRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (request.OfferId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OfferId cannot be empty.");

        if (request.CallerUserId != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(request.OrganisationId, request.CallerUserId, ct);
            if (!isMember)
            {
                return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        var offer = await _repository.GetByIdAsync(request.OfferId, ct);
        if (offer == null)
            return JobOfferResult.Fail(JobOfferErrorCodes.NotFound, $"Job offer '{request.OfferId}' was not found.");

        if (offer.OrganisationId != request.OrganisationId)
            return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "Offer does not belong to the organisation.");

        try
        {
            offer.Send(request.ExpiresAt);
            await _repository.UpdateAsync(offer, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully sent offer {OfferId}.", offer.Id);
            return JobOfferResult.Ok(JobOfferDto.FromDomain(offer));
        }
        catch (InvalidOperationException ex)
        {
            return JobOfferResult.Fail(JobOfferErrorCodes.Conflict, ex.Message);
        }
    }

    public async Task<JobOfferResult> AcceptOfferAsync(
        AcceptJobOfferRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (request.OfferId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OfferId cannot be empty.");

        if (request.CallerUserId == Guid.Empty ||
            !await _repository.IsUserOrganisationMemberAsync(request.OrganisationId, request.CallerUserId, ct))
            return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "User is not an authorized member of the organisation.");

        var offer = await _repository.GetByIdAsync(request.OfferId, ct);
        if (offer == null)
            return JobOfferResult.Fail(JobOfferErrorCodes.NotFound, $"Job offer '{request.OfferId}' was not found.");

        if (offer.OrganisationId != request.OrganisationId)
            return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "Offer does not belong to the organisation.");

        try
        {
            offer.Accept(request.RespondedAt, request.Notes);
            await _repository.UpdateAsync(offer, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully accepted offer {OfferId}.", offer.Id);
            return JobOfferResult.Ok(JobOfferDto.FromDomain(offer));
        }
        catch (InvalidOperationException ex)
        {
            return JobOfferResult.Fail(JobOfferErrorCodes.Conflict, ex.Message);
        }
    }

    public async Task<JobOfferResult> DeclineOfferAsync(
        DeclineJobOfferRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (request.OfferId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OfferId cannot be empty.");

        if (request.CallerUserId == Guid.Empty ||
            !await _repository.IsUserOrganisationMemberAsync(request.OrganisationId, request.CallerUserId, ct))
            return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "User is not an authorized member of the organisation.");

        var offer = await _repository.GetByIdAsync(request.OfferId, ct);
        if (offer == null)
            return JobOfferResult.Fail(JobOfferErrorCodes.NotFound, $"Job offer '{request.OfferId}' was not found.");

        if (offer.OrganisationId != request.OrganisationId)
            return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "Offer does not belong to the organisation.");

        try
        {
            offer.Decline(request.Reason, request.RespondedAt);
            await _repository.UpdateAsync(offer, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully declined offer {OfferId}.", offer.Id);
            return JobOfferResult.Ok(JobOfferDto.FromDomain(offer));
        }
        catch (InvalidOperationException ex)
        {
            return JobOfferResult.Fail(JobOfferErrorCodes.Conflict, ex.Message);
        }
    }

    public async Task<JobOfferResult> WithdrawOfferAsync(
        WithdrawJobOfferRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (request.OfferId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OfferId cannot be empty.");

        if (request.CallerUserId != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(request.OrganisationId, request.CallerUserId, ct);
            if (!isMember)
            {
                return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        var offer = await _repository.GetByIdAsync(request.OfferId, ct);
        if (offer == null)
            return JobOfferResult.Fail(JobOfferErrorCodes.NotFound, $"Job offer '{request.OfferId}' was not found.");

        if (offer.OrganisationId != request.OrganisationId)
            return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "Offer does not belong to the organisation.");

        try
        {
            offer.Withdraw(request.Reason, request.WithdrawnAt);
            await _repository.UpdateAsync(offer, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully withdrew offer {OfferId}.", offer.Id);
            return JobOfferResult.Ok(JobOfferDto.FromDomain(offer));
        }
        catch (InvalidOperationException ex)
        {
            return JobOfferResult.Fail(JobOfferErrorCodes.Conflict, ex.Message);
        }
    }

    public async Task<JobOfferResult> UpdateOfferTermsAsync(
        UpdateJobOfferTermsRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (request.OfferId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OfferId cannot be empty.");

        if (request.CallerUserId != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(request.OrganisationId, request.CallerUserId, ct);
            if (!isMember)
            {
                return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        var offer = await _repository.GetByIdAsync(request.OfferId, ct);
        if (offer == null)
            return JobOfferResult.Fail(JobOfferErrorCodes.NotFound, $"Job offer '{request.OfferId}' was not found.");

        if (offer.OrganisationId != request.OrganisationId)
            return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "Offer does not belong to the organisation.");

        try
        {
            offer.UpdateTerms(request.ProposedStartDate, request.ExpiresAt, request.OfferedCompensationJson, request.Notes);
            await _repository.UpdateAsync(offer, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully updated offer terms {OfferId}.", offer.Id);
            return JobOfferResult.Ok(JobOfferDto.FromDomain(offer));
        }
        catch (InvalidOperationException ex)
        {
            return JobOfferResult.Fail(JobOfferErrorCodes.Conflict, ex.Message);
        }
        catch (ArgumentException ex)
        {
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, ex.Message);
        }
    }

    public async Task<JobOfferResult> GetOfferByIdAsync(
        Guid organisationId,
        Guid offerId,
        Guid callerUserId,
        CancellationToken ct = default)
    {
        if (organisationId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (offerId == Guid.Empty)
            return JobOfferResult.Fail(JobOfferErrorCodes.ValidationFailed, "OfferId cannot be empty.");

        if (callerUserId != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(organisationId, callerUserId, ct);
            if (!isMember)
            {
                return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        var offer = await _repository.GetByIdAsync(offerId, ct);
        if (offer == null)
            return JobOfferResult.Fail(JobOfferErrorCodes.NotFound, $"Job offer '{offerId}' was not found.");

        if (offer.OrganisationId != organisationId)
            return JobOfferResult.Fail(JobOfferErrorCodes.Forbidden, "Offer does not belong to the organisation.");

        return JobOfferResult.Ok(JobOfferDto.FromDomain(offer));
    }

    public async Task<JobOfferListResult> GetOffersByApplicationIdAsync(
        Guid organisationId,
        Guid applicationId,
        Guid callerUserId,
        CancellationToken ct = default)
    {
        if (organisationId == Guid.Empty)
            return JobOfferListResult.Fail(JobOfferErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (applicationId == Guid.Empty)
            return JobOfferListResult.Fail(JobOfferErrorCodes.ValidationFailed, "ApplicationId cannot be empty.");

        if (callerUserId != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(organisationId, callerUserId, ct);
            if (!isMember)
            {
                return JobOfferListResult.Fail(JobOfferErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        var application = await _repository.GetApplicationWithJobAsync(applicationId, ct);
        if (application == null)
            return JobOfferListResult.Fail(JobOfferErrorCodes.NotFound, $"Application '{applicationId}' was not found.");

        if (application.JobPosting == null || application.JobPosting.OrganisationId != organisationId)
            return JobOfferListResult.Fail(JobOfferErrorCodes.Forbidden, "Application does not belong to the organisation.");

        var offers = await _repository.GetByApplicationIdAsync(applicationId, ct);
        var dtos = offers.Select(JobOfferDto.FromDomain).ToList();

        return JobOfferListResult.Ok(dtos);
    }
}
