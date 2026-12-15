using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E11;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IndiaWorks.Infrastructure.Persistence.Configurations.E11;

public sealed class CandidateContactRevealConfiguration : IEntityTypeConfiguration<CandidateContactReveal>
{
    public void Configure(EntityTypeBuilder<CandidateContactReveal> builder)
    {
        builder.ToTable("CandidateContactReveal", "dbo", table =>
        {
            table.HasCheckConstraint(
                "CK_CandidateContactReveal_RevealScope",
                "[RevealScope] IN ('PHONE_EMAIL','PHONE_ONLY','EMAIL_ONLY')");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganisationId)
            .IsRequired();

        builder.Property(x => x.EmployerUserAccountId)
            .IsRequired();

        builder.Property(x => x.CandidateProfileId)
            .IsRequired();

        builder.Property(x => x.JobPostingId)
            .IsRequired(false);

        builder.Property(x => x.EntitlementUsageEventId)
            .IsRequired(false);

        builder.Property(x => x.RevealScope)
            .IsRequired()
            .HasMaxLength(CandidateContactReveal.MaxRevealScopeLength)
            .IsUnicode(false)
            .HasDefaultValue(CandidateContactRevealScope.PhoneEmail);

        builder.Property(x => x.Reason)
            .IsRequired()
            .HasMaxLength(CandidateContactReveal.MaxReasonLength)
            .HasDefaultValue(CandidateContactRevealReason.RecruitmentOutreach);

        builder.Property(x => x.IdempotencyKey)
            .IsRequired()
            .HasMaxLength(CandidateContactReveal.MaxIdempotencyKeyLength)
            .IsUnicode(false);

        builder.Property(x => x.RevealedAt)
            .IsRequired()
            .HasPrecision(3);

        builder.HasOne(x => x.Organisation)
            .WithMany()
            .HasForeignKey(x => x.OrganisationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.EmployerUserAccount)
            .WithMany()
            .HasForeignKey(x => x.EmployerUserAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CandidateProfile)
            .WithMany()
            .HasForeignKey(x => x.CandidateProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.JobPosting)
            .WithMany()
            .HasForeignKey(x => x.JobPostingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.EntitlementUsageEvent)
            .WithMany()
            .HasForeignKey(x => x.EntitlementUsageEventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.OrganisationId, x.IdempotencyKey })
            .IsUnique()
            .HasDatabaseName("UQ_Reveal_Idempotency");

        builder.HasIndex(x => new { x.OrganisationId, x.RevealedAt })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Reveal_Org_Time");

        builder.HasIndex(x => new { x.OrganisationId, x.CandidateProfileId })
            .HasDatabaseName("IX_Reveal_Org_Candidate");
    }
}

public sealed class EfCandidateContactRevealRepository(AppDbContext dbContext) : ICandidateContactRevealRepository
{
    public async Task<CandidateContactReveal?> GetByIdempotencyKeyAsync(
        Guid organisationId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var key = idempotencyKey.Trim();
        return await dbContext.CandidateContactReveals
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.OrganisationId == organisationId && x.IdempotencyKey == key,
                cancellationToken);
    }

    public async Task<IReadOnlyList<CandidateContactReveal>> GetByOrganisationAndCandidateAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.CandidateContactReveals
            .AsNoTracking()
            .Where(x => x.OrganisationId == organisationId && x.CandidateProfileId == candidateProfileId)
            .OrderByDescending(x => x.RevealedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        CandidateContactReveal reveal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reveal);
        dbContext.CandidateContactReveals.Add(reveal);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
