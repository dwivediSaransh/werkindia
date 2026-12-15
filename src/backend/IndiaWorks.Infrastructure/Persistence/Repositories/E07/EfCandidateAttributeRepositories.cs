using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E07;

public sealed class EfCandidateCredentialRepository(AppDbContext dbContext) : ICandidateCredentialRepository
{
    public async Task<IReadOnlyList<CandidateCredential>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CandidateCredentials
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfCandidateEducationRepository(AppDbContext dbContext) : ICandidateEducationRepository
{
    public async Task<IReadOnlyList<CandidateEducation>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CandidateEducations
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfCandidateSkillRepository(AppDbContext dbContext) : ICandidateSkillRepository
{
    public async Task<IReadOnlyList<CandidateSkill>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CandidateSkills
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfCandidateLanguageRepository(AppDbContext dbContext) : ICandidateLanguageRepository
{
    public async Task<IReadOnlyList<CandidateLanguage>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CandidateLanguages
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfCandidateLocationPreferenceRepository(AppDbContext dbContext) : ICandidateLocationPreferenceRepository
{
    public async Task<IReadOnlyList<CandidateLocationPreference>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CandidateLocationPreferences
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfCandidateOccupationRepository(AppDbContext dbContext) : ICandidateOccupationRepository
{
    public async Task<IReadOnlyList<CandidateOccupation>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CandidateOccupations
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public sealed class EfCandidateWorkPreferenceRepository(AppDbContext dbContext) : ICandidateWorkPreferenceRepository
{
    public async Task<CandidateWorkPreference?> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CandidateWorkPreferences
            .FirstOrDefaultAsync(x => x.CandidateProfileId == candidateProfileId, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
