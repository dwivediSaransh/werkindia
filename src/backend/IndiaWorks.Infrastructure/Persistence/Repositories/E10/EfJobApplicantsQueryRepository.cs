using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E10;

public sealed class EfJobApplicantsQueryRepository(AppDbContext db) : IJobApplicantsQueryRepository
{
    public async Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default)
    {
        return await db.JobPostings
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == jobPostingId, ct);
    }

    public async Task<int> CountApplicationsByJobAsync(
        Guid jobPostingId,
        string? status = null,
        string? stage = null,
        Guid? organisationId = null,
        CancellationToken ct = default)
    {
        var query = db.CandidateApplications
            .AsNoTracking()
            .Where(a => a.JobPostingId == jobPostingId);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ApplicationStatus>(status, true, out var appStatus))
        {
            query = query.Where(a => a.Status == appStatus);
        }

        if (!string.IsNullOrWhiteSpace(stage) && organisationId.HasValue)
        {
            var matchingCandidateIds = db.EmployerCandidateRelationships
                .AsNoTracking()
                .Where(r => r.OrganisationId == organisationId.Value && r.Stage == stage)
                .Select(r => r.CandidateProfileId);

            if (string.Equals(stage, RelationshipStage.New, StringComparison.OrdinalIgnoreCase))
            {
                var existingRelCandidateIds = db.EmployerCandidateRelationships
                    .AsNoTracking()
                    .Where(r => r.OrganisationId == organisationId.Value)
                    .Select(r => r.CandidateProfileId);

                query = query.Where(a => matchingCandidateIds.Contains(a.CandidateProfileId) || !existingRelCandidateIds.Contains(a.CandidateProfileId));
            }
            else
            {
                query = query.Where(a => matchingCandidateIds.Contains(a.CandidateProfileId));
            }
        }

        return await query.CountAsync(ct);
    }

    public async Task<IReadOnlyList<CandidateApplication>> GetApplicationsByJobAsync(
        Guid jobPostingId,
        int skip,
        int take,
        string? status = null,
        string? stage = null,
        Guid? organisationId = null,
        CancellationToken ct = default)
    {
        var query = db.CandidateApplications
            .AsNoTracking()
            .Where(a => a.JobPostingId == jobPostingId);

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ApplicationStatus>(status, true, out var appStatus))
        {
            query = query.Where(a => a.Status == appStatus);
        }

        if (!string.IsNullOrWhiteSpace(stage) && organisationId.HasValue)
        {
            var matchingCandidateIds = db.EmployerCandidateRelationships
                .AsNoTracking()
                .Where(r => r.OrganisationId == organisationId.Value && r.Stage == stage)
                .Select(r => r.CandidateProfileId);

            if (string.Equals(stage, RelationshipStage.New, StringComparison.OrdinalIgnoreCase))
            {
                var existingRelCandidateIds = db.EmployerCandidateRelationships
                    .AsNoTracking()
                    .Where(r => r.OrganisationId == organisationId.Value)
                    .Select(r => r.CandidateProfileId);

                query = query.Where(a => matchingCandidateIds.Contains(a.CandidateProfileId) || !existingRelCandidateIds.Contains(a.CandidateProfileId));
            }
            else
            {
                query = query.Where(a => matchingCandidateIds.Contains(a.CandidateProfileId));
            }
        }

        return await query
            .OrderByDescending(a => a.AppliedAt)
            .Skip(skip)
            .Take(take)
            .Include(a => a.RequirementAnswers)
            .Include(a => a.CandidateProfile)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlySet<Guid>> GetUnlockedCandidateIdsAsync(
        Guid organisationId,
        IEnumerable<Guid> candidateProfileIds,
        CancellationToken ct = default)
    {
        var idList = candidateProfileIds.ToList();
        var unlocked = await db.OrganisationCandidateUnlocks
            .AsNoTracking()
            .Where(u => u.OrganisationId == organisationId && idList.Contains(u.CandidateProfileId))
            .Select(u => u.CandidateProfileId)
            .ToListAsync(ct);

        return new HashSet<Guid>(unlocked);
    }

    public async Task<IReadOnlyDictionary<Guid, EmployerCandidateRelationship>> GetRelationshipsAsync(
        Guid organisationId,
        IEnumerable<Guid> candidateProfileIds,
        CancellationToken ct = default)
    {
        var idList = candidateProfileIds.ToList();
        var rels = await db.EmployerCandidateRelationships
            .AsNoTracking()
            .Where(r => r.OrganisationId == organisationId && idList.Contains(r.CandidateProfileId))
            .Include(r => r.Notes)
            .Include(r => r.TagAssignments)
                .ThenInclude(ta => ta.Tag)
            .ToListAsync(ct);

        return rels.ToDictionary(r => r.CandidateProfileId);
    }

    public async Task<IReadOnlyDictionary<Guid, (string? Phone, string? Email)>> GetUserContactDetailsAsync(
        IEnumerable<Guid> userAccountIds,
        CancellationToken ct = default)
    {
        var idList = userAccountIds.ToList();
        var users = await db.UserAccounts
            .AsNoTracking()
            .Where(u => idList.Contains(u.Id))
            .Include(u => u.Identifiers)
            .ToListAsync(ct);

        var result = new Dictionary<Guid, (string? Phone, string? Email)>();
        foreach (var u in users)
        {
            var phone = u.Identifiers.FirstOrDefault(i => i.Provider.Equals("phone", StringComparison.OrdinalIgnoreCase))?.Identifier;
            var email = u.Identifiers.FirstOrDefault(i => i.Provider.Equals("email", StringComparison.OrdinalIgnoreCase))?.Identifier;
            result[u.Id] = (phone, email);
        }

        return result;
    }
}
