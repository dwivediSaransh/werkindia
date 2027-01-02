using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E16;

namespace IndiaWorks.Application.Features.E16.Ports;

public sealed record JobMarketInfo(
    Guid JobPostingId,
    DraftStatus Status,
    string CountryCode,
    Guid? GeographyId,
    DateTime? PostedAt);

public interface IJobMarketReader
{
    Task<JobMarketInfo?> GetJobMarketAsync(Guid jobPostingId, CancellationToken ct);
}

public interface ICandidateDirectory
{
    Task<bool> ExistsActiveAsync(Guid candidateProfileId, CancellationToken ct);
}

public interface IOrganisationDirectory
{
    Task<bool> ExistsAsync(Guid organisationId, CancellationToken ct);
}

public interface IAcquisitionLeadRepository
{
    Task<AcquisitionPersistenceResult> RecordLeadWithReceiptAsync(
        AcquisitionLead lead,
        AcquisitionReceipt receipt,
        AcquisitionAuditEntry audit,
        CancellationToken ct);

    Task<AcquisitionLead?> FindLeadWithConsentsAsync(Guid leadId, CancellationToken ct);

    Task<bool> FindIdentityConflictAsync(
        Guid? candidateProfileId,
        Guid? organisationId,
        string? emailHash,
        string? phoneHash,
        CancellationToken ct);

    Task<IReadOnlyList<AcquisitionLeadSummary>> ListLeadsAsync(int take, CancellationToken ct);

    Task<int> CountLeadsAsync(CancellationToken ct);

    Task<IReadOnlyList<MarketLeadCount>> CountLeadsByMarketAsync(CancellationToken ct);

    Task<int> CountMarketingEligibleAsync(DateTime atUtc, CancellationToken ct);

    Task<int> CountFollowUpEligibleAsync(DateTime atUtc, CancellationToken ct);
}
