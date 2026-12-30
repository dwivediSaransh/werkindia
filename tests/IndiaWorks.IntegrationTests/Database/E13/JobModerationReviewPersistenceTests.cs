using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E13;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.IntegrationTests.Database.E13;

public sealed class JobModerationReviewPersistenceTests(SqlServerContainerFixture database)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task MigratedDatabase_KeepsModerationSeparateAndEnforcesOneReviewPerJob()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(database.ConnectionString)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.MigrateAsync();
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());

        var organisation = Organisation.Create("Test employer");
        var job = JobPosting.Create(organisation.Id, "Driver", "Local route", EngagementMode.FullTime);
        var review = JobModerationReview.Create(job.Id);
        context.AddRange(organisation, job, review);
        await context.SaveChangesAsync();

        review.Approve();
        review.Suspend("Policy review");
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        Assert.Equal(DraftStatus.Draft, (await context.JobPostings.AsNoTracking().SingleAsync()).Status);
        var saved = await context.JobModerationReviews.AsNoTracking().SingleAsync();
        Assert.Equal(job.Id, saved.JobPostingId);
        Assert.Equal(ModerationStatus.Suspended, saved.Status);

        context.JobModerationReviews.Add(JobModerationReview.Create(job.Id));
        var duplicate = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        Assert.Contains(Assert.IsType<SqlException>(duplicate.InnerException).Number, new[] { 2601, 2627 });
        context.ChangeTracker.Clear();

        context.JobModerationReviews.Add(JobModerationReview.Create(Guid.NewGuid()));
        var missingJob = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        Assert.Equal(547, Assert.IsType<SqlException>(missingJob.InnerException).Number);
    }
}
