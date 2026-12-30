using System.Diagnostics;
using IndiaWorks.Application;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using IndiaWorks.Infrastructure;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E07;
using IndiaWorks.IntegrationTests.Database;
using IndiaWorks.Workers.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Path = System.IO.Path;

namespace IndiaWorks.IntegrationTests.Workers;

public sealed class JobSearchProjectionRebuildWorkerTests(SqlServerContainerFixture database)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task FullRebuildReplacesEveryPageAndUsesCanonicalEmployerAndCompensation()
    {
        await using var db = await ResetAndMigrateAsync();
        var unverified = Organisation.Create("Fixture employer", nic2025Code: "49");
        var verified = Organisation.Create("Fixture verified employer");
        verified.UpdateVerificationStatus(VerificationStatus.Verified);
        var jobs = Enumerable.Range(1, 5).Select(number =>
            PublishedJob(number == 1 ? verified.Id : unverified.Id, $"Driver {number}")).ToArray();
        var stale = StaleProjection(jobs[0]);
        stale.AddLanguage("en", "English", isRequired: true);
        db.AddRange(unverified, verified);
        db.AddRange(jobs);
        db.JobSearchProjections.Add(stale);
        db.CompensationPackages.Add(CompensationPackage.Create(jobs[0].Id, CurrencyCode.INR, PayFrequency.Monthly,
            grossMinAmount: 18_000m, grossMaxAmount: 22_000m));
        await db.SaveChangesAsync();

        var through = DateTime.UtcNow.AddMinutes(1);
        await using var services = BuildServices(through);
        var worker = services.GetRequiredService<JobSearchProjectionRebuildWorker>();
        var result = await worker.ExecuteRebuildAsync(new(BatchSize: 2));

        Assert.True(result.IsSuccess);
        Assert.Equal(through, result.WatermarkUtc);
        Assert.Equal(5, result.TotalProcessed);
        Assert.Equal(5, result.TotalProjected);
        var rows = await db.JobSearchProjections.AsNoTracking().ToListAsync();
        Assert.Equal(jobs.Select(job => job.Id).Order(), rows.Select(row => row.JobPostingId).Order());
        var first = Assert.Single(rows, row => row.JobPostingId == jobs[0].Id);
        Assert.Equal(verified.LegalName, first.OrganisationName);
        Assert.True(first.IsOrganisationVerified);
        Assert.Equal(18_000m, first.MinSalary);
        Assert.Equal(22_000m, first.MaxSalary);
        Assert.All(rows.Where(row => row.OrganisationId == unverified.Id), row =>
        {
            Assert.Equal(unverified.LegalName, row.OrganisationName);
            Assert.Equal("49", row.OrganisationIndustryCode);
            Assert.False(row.IsOrganisationVerified);
        });
        Assert.Empty(await db.Set<JobSearchLanguageBridge>().AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task IncrementalRebuildKeepsOlderAndFutureRowsAndRemovesClosedJobs()
    {
        await using var db = await ResetAndMigrateAsync();
        var org = Organisation.Create("Fixture employer");
        var older = PublishedJob(org.Id, "Older driver");
        var closed = PublishedJob(org.Id, "Closed driver");
        closed.Close();
        var updated = PublishedJob(org.Id, "Updated driver");
        var future = PublishedJob(org.Id, "Later driver");
        db.AddRange(org, older, closed, updated, future);
        var through = DateTime.UtcNow.AddMinutes(1);
        var since = through.AddHours(-1);
        db.Entry(older).Property(job => job.UpdatedAt).CurrentValue = since.AddDays(-1);
        db.Entry(future).Property(job => job.UpdatedAt).CurrentValue = through.AddHours(1);
        db.JobSearchProjections.AddRange(StaleProjection(older), StaleProjection(closed), StaleProjection(future));
        await db.SaveChangesAsync();

        await using var services = BuildServices(through);
        var worker = services.GetRequiredService<JobSearchProjectionRebuildWorker>();
        var result = await worker.ExecuteRebuildAsync(new(since, TruncateBeforeRebuild: false, BatchSize: 1));

        Assert.True(result.IsSuccess);
        Assert.Equal(through, result.WatermarkUtc);
        Assert.Equal(2, result.TotalProcessed);
        Assert.Equal(1, result.TotalProjected);
        var rows = await db.JobSearchProjections.AsNoTracking().ToDictionaryAsync(row => row.JobPostingId);
        Assert.Equal("Existing projection", rows[older.Id].Title);
        Assert.Equal("Existing projection", rows[future.Id].Title);
        Assert.Equal(updated.Title, rows[updated.Id].Title);
        Assert.False(rows.ContainsKey(closed.Id));
    }

    [Fact]
    public async Task FailedPageRestoresThePreviousProjectionAndItsFacets()
    {
        await using var db = await ResetAndMigrateAsync();
        var org = Organisation.Create("Fixture employer");
        var first = PublishedJob(org.Id, "First driver");
        var second = PublishedJob(org.Id, "Second driver");
        var stale = StaleProjection(first);
        stale.AddLanguage("en", "English", isRequired: true);
        db.AddRange(org, first, second, stale);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var store = new FailSecondPageStore(new EfJobSearchRebuildStore(db));
        var handler = new RebuildJobSearchProjectionsHandler(store, TimeProvider.System,
            NullLogger<RebuildJobSearchProjectionsHandler>.Instance);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(new(BatchSize: 1)));
        Assert.Equal("Fixture failure after the second write.", error.Message);
        var projection = await db.JobSearchProjections.AsNoTracking().Include(row => row.Languages).SingleAsync();
        Assert.Equal(stale.Id, projection.Id);
        Assert.Single(projection.Languages);
    }

    [Fact]
    public async Task CommandLineUsesTheConfiguredDatabaseAndReturnsAReusableWatermark()
    {
        await using var db = await ResetAndMigrateAsync();
        var organisation = Organisation.Create("Fixture CLI employer");
        var job = PublishedJob(organisation.Id, "CLI driver");
        db.AddRange(organisation, job);
        await db.SaveChangesAsync();

        var firstOutput = await RunCommandAsync();
        var watermark = Assert.Single(firstOutput.Split('\n'), line => line.StartsWith("Job search rebuild committed. Watermark: "))
            .Split(": ", 2)[1].Trim();
        var firstProjection = await db.JobSearchProjections.AsNoTracking().SingleAsync();
        Assert.Equal(job.Id, firstProjection.JobPostingId);

        await RunCommandAsync(watermark);
        var unchanged = await db.JobSearchProjections.AsNoTracking().SingleAsync();
        Assert.Equal(firstProjection.Id, unchanged.Id);
    }

    private async Task<string> RunCommandAsync(string? watermark = null)
    {
        var testOutput = new DirectoryInfo(AppContext.BaseDirectory);
        var repository = testOutput;
        while (!File.Exists(Path.Combine(repository.FullName, "IndiaWorks.slnx")))
            repository = repository.Parent ?? throw new InvalidOperationException("Worker source checkout is unavailable.");

        var workerOutput = Path.Combine(repository.FullName, "src", "backend", "IndiaWorks.Workers", "bin",
            testOutput.Parent!.Name, testOutput.Name);
        var workerAssembly = Path.Combine(workerOutput, "IndiaWorks.Workers.dll");
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workerOutput,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add(workerAssembly);
        start.ArgumentList.Add("--rebuild-job-search");
        if (watermark is not null) start.ArgumentList.Add(watermark);
        start.Environment["ConnectionStrings__IndiaWorksDb"] = database.ConnectionString;
        start.Environment["DOTNET_ENVIRONMENT"] = "Testing";

        using var process = Process.Start(start) ?? throw new InvalidOperationException("Could not start the worker command.");
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
            throw;
        }

        Assert.True(process.ExitCode == 0, await stderr);
        return await stdout;
    }

    private async Task<AppDbContext> ResetAndMigrateAsync()
    {
        database.ResetDatabase();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(database.ConnectionString).Options;
        var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
        return db;
    }

    private ServiceProvider BuildServices(DateTime through)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString,
        }).Build();
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<TimeProvider>(new FixedClock(through));
        services.AddIndiaWorksApplication();
        services.AddIndiaWorksInfrastructure(config);
        services.AddSingleton<JobSearchProjectionRebuildWorker>();
        return services.BuildServiceProvider();
    }

    private static JobPosting PublishedJob(Guid organisationId, string title)
    {
        var job = JobPosting.Create(organisationId, title, "Fixture driver duties", EngagementMode.Contract);
        job.Submit();
        job.Publish();
        return job;
    }

    private static JobSearchProjection StaleProjection(JobPosting job) => JobSearchProjection.Create(
        job.Id, job.OrganisationId, "Previous employer", "Existing projection", EngagementMode.Contract, WorkMode.Onsite);

    private sealed class FixedClock(DateTime utc) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(utc);
    }

    private sealed class FailSecondPageStore(IJobSearchRebuildStore store) : IJobSearchRebuildStore
    {
        private int pages;

        public Task<RebuildJobSearchProjectionsResult> InTransactionAsync(
            Func<Task<RebuildJobSearchProjectionsResult>> rebuild, CancellationToken ct) => store.InTransactionAsync(rebuild, ct);

        public Task<IReadOnlyList<JobSearchRebuildSource>> ReadPageAsync(
            DateTime? since, DateTime through, Guid? afterId, int size, CancellationToken ct) =>
            store.ReadPageAsync(since, through, afterId, size, ct);

        public Task ClearAsync(CancellationToken ct) => store.ClearAsync(ct);

        public async Task WritePageAsync(IReadOnlyList<JobSearchProjection> projections, IReadOnlyList<Guid> replaceIds, CancellationToken ct)
        {
            await store.WritePageAsync(projections, replaceIds, ct);
            if (++pages == 2) throw new InvalidOperationException("Fixture failure after the second write.");
        }
    }
}
