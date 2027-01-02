using IndiaWorks.Application.Features.E16;
using IndiaWorks.Application.Features.E16.Ports;
using IndiaWorks.Domain.E16;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E16;

public sealed class EfAcquisitionLeadRepository(AppDbContext db) : IAcquisitionLeadRepository
{
    public async Task<AcquisitionPersistenceResult> RecordLeadWithReceiptAsync(
        AcquisitionLead lead,
        AcquisitionReceipt receipt,
        AcquisitionAuditEntry audit,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(lead);
        ArgumentNullException.ThrowIfNull(receipt);
        ArgumentNullException.ThrowIfNull(audit);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var existing = await db.AcquisitionReceipts.AsNoTracking().FirstOrDefaultAsync(
            r => r.SourceAccountId == receipt.SourceAccountId && r.SourceEventId == receipt.SourceEventId,
            ct);
        if (existing is not null)
        {
            await transaction.CommitAsync(ct);
            return new AcquisitionPersistenceResult(existing, await LoadLeadAsync(existing.LeadId, ct), false);
        }

        db.AcquisitionLeads.Add(lead);
        db.AcquisitionReceipts.Add(receipt);
        db.AcquisitionAuditEntries.Add(audit);

        try
        {
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return new AcquisitionPersistenceResult(receipt, lead, true);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            await transaction.RollbackAsync(ct);

            var duplicate = await db.AcquisitionReceipts.AsNoTracking().FirstOrDefaultAsync(
                r => r.SourceAccountId == receipt.SourceAccountId && r.SourceEventId == receipt.SourceEventId,
                ct);
            if (duplicate is null)
            {
                throw;
            }

            return new AcquisitionPersistenceResult(duplicate, await LoadLeadAsync(duplicate.LeadId, ct), false);
        }
    }

    public async Task<AcquisitionLead?> FindLeadWithConsentsAsync(Guid leadId, CancellationToken ct)
    {
        return await db.AcquisitionLeads
            .Include(l => l.Consents)
            .Include(l => l.AuditEntries)
            .FirstOrDefaultAsync(l => l.Id == leadId, ct);
    }

    public async Task<bool> FindIdentityConflictAsync(
        Guid? candidateProfileId,
        Guid? organisationId,
        string? emailHash,
        string? phoneHash,
        CancellationToken ct)
    {
        var query = db.AcquisitionLeads.Where(l => l.State != AcquisitionLeadState.Anonymized);

        if (candidateProfileId is { } candidate)
        {
            query = query.Where(l => l.CandidateProfileId == candidate);
        }

        if (organisationId is { } organisation)
        {
            query = query.Where(l => l.OrganisationId == organisation);
        }

        if (emailHash is not null)
        {
            query = query.Where(l => l.ContactEmailHash == emailHash);
        }

        if (phoneHash is not null)
        {
            query = query.Where(l => l.ContactPhoneHash == phoneHash);
        }

        return await query.AnyAsync(ct);
    }

    public async Task<IReadOnlyList<AcquisitionLeadSummary>> ListLeadsAsync(int take, CancellationToken ct)
    {
        var safeTake = Math.Clamp(take, 1, 500);
        return await db.AcquisitionLeads
            .AsNoTracking()
            .OrderByDescending(l => l.CreatedAt)
            .Take(safeTake)
            .Select(l => new AcquisitionLeadSummary(
                l.Id,
                l.LeadType,
                l.State,
                l.Source,
                l.CountryCode,
                l.JobPostingId,
                l.OrganisationId,
                l.CandidateProfileId,
                l.MatchStatus,
                l.ReviewReason,
                l.CreatedAt,
                l.AnonymizedAt))
            .ToListAsync(ct);
    }

    public Task<int> CountLeadsAsync(CancellationToken ct) => db.AcquisitionLeads.CountAsync(ct);

    public async Task<IReadOnlyList<MarketLeadCount>> CountLeadsByMarketAsync(CancellationToken ct)
    {
        var counts = await db.AcquisitionLeads
            .GroupBy(l => l.CountryCode)
            .Select(g => new { CountryCode = g.Key, LeadCount = g.Count() })
            .ToListAsync(ct);
        var markets = await db.Markets.AsNoTracking().ToDictionaryAsync(m => m.CountryCode, m => m, ct);

        return counts
            .Select(c =>
            {
                markets.TryGetValue(c.CountryCode, out var market);
                return new MarketLeadCount(c.CountryCode, market?.Currency, market?.Enabled ?? false, c.LeadCount);
            })
            .ToList();
    }

    public Task<int> CountMarketingEligibleAsync(DateTime atUtc, CancellationToken ct) =>
        db.AcquisitionLeads.CountAsync(l => l.Consents.Any(c =>
            c.Purpose == AcquisitionConsentPurpose.Marketing &&
            c.Status == AcquisitionConsentStatus.Granted &&
            c.GrantedAt.HasValue && c.GrantedAt.Value <= atUtc &&
            (!c.ExpiresAt.HasValue || c.ExpiresAt.Value > atUtc)), ct);

    public Task<int> CountFollowUpEligibleAsync(DateTime atUtc, CancellationToken ct) =>
        db.AcquisitionLeads.CountAsync(l => l.Consents.Any(c =>
            c.Purpose == AcquisitionConsentPurpose.FollowUp &&
            c.Status == AcquisitionConsentStatus.Granted &&
            c.GrantedAt.HasValue && c.GrantedAt.Value <= atUtc &&
            (!c.ExpiresAt.HasValue || c.ExpiresAt.Value > atUtc)), ct);

    private async Task<AcquisitionLead?> LoadLeadAsync(Guid? leadId, CancellationToken ct)
    {
        if (leadId is not { } id)
        {
            return null;
        }

        return await db.AcquisitionLeads.AsNoTracking().Include(l => l.Consents).FirstOrDefaultAsync(l => l.Id == id, ct);
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        for (var current = exception; current is not null; current = current.InnerException as DbUpdateException)
        {
            if (current.InnerException is SqlException sql && (sql.Number is 2601 or 2627))
            {
                return true;
            }
        }

        return false;
    }
}
