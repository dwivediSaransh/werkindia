using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E09;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.IntegrationTests.Database.E09;

public sealed class JobLinkPersistenceTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task ExistingMigrationEnforcesStablePublicIdentityAndRemovesCandidateAttribution()
    {
        var organisation = Organisation.Create("Job link fixture employer");
        var account = UserAccount.Create("Job link fixture candidate");
        var candidate = CandidateProfile.Create(account.Id);
        var job = JobPosting.Create(organisation.Id, "Driver", "Fixture job", EngagementMode.FullTime);
        var otherJob = JobPosting.Create(organisation.Id, "Helper", "Another fixture job", EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        otherJob.Submit();
        otherJob.Publish();
        var publicLink = JobPublicLink.Create(job.Id, "DELIVERY01", "delivery-driver", isActive: false);
        var attribution = new byte[32];
        attribution[0] = 4;
        var share = JobShareLink.Create(job.Id, "WhatsApp", attribution, candidate.Id);

        await using (var seed = Context())
        {
            Assert.False(seed.Database.HasPendingModelChanges());
            await seed.Database.MigrateAsync();
            seed.AddRange(organisation, account, candidate, job, otherJob, publicLink, share);
            await seed.SaveChangesAsync();
        }

        await AssertDuplicateAsync(JobPublicLink.Create(otherJob.Id, publicLink.PublicCode));
        await AssertDuplicateAsync(JobPublicLink.Create(job.Id, "DIFFERENT01"));

        await using var verify = Context();
        var retainedLink = await verify.Set<JobPublicLink>().SingleAsync();
        Assert.Equal(job.Id, retainedLink.JobPostingId);
        Assert.Equal("DELIVERY01", retainedLink.PublicCode);
        Assert.Equal("delivery-driver", retainedLink.Slug);
        Assert.False(retainedLink.IsActive);

        await verify.CandidateProfiles.Where(x => x.Id == candidate.Id).ExecuteDeleteAsync();
        var retainedShares = await verify.Set<JobShareLink>().ToListAsync();
        var retainedShare = Assert.Single(retainedShares);
        Assert.Equal(share.Id, retainedShare.Id);
        Assert.Null(retainedShare.CandidateProfileId);
        Assert.Equal("WHATSAPP", retainedShare.Channel);
        Assert.Equal(attribution, retainedShare.AttributionTokenHash);
        retainedShare.Revoke();
        await verify.SaveChangesAsync();
        Assert.True((await verify.Set<JobShareLink>().AsNoTracking().SingleAsync()).IsRevoked);

        await verify.JobPostings.Where(x => x.Id == job.Id).ExecuteDeleteAsync();
        Assert.Empty(await verify.Set<JobPublicLink>().ToListAsync());
        Assert.Empty(await verify.Set<JobShareLink>().ToListAsync());
    }

    private async Task AssertDuplicateAsync(JobPublicLink link)
    {
        await using var db = Context();
        db.Add(link);
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains(Assert.IsType<SqlException>(error.InnerException).Number, new[] { 2601, 2627 });
    }

    private AppDbContext Context() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(database.ConnectionString).Options);
}
