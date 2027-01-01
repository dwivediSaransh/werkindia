using System.Globalization;
using IndiaWorks.Application;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Infrastructure;
using IndiaWorks.Workers;
using IndiaWorks.Workers.Workers;

var rebuildSearch = args.Length > 0 && args[0] == "--rebuild-job-search";
DateTime? watermark = null;
if (rebuildSearch)
{
    if (args.Length == 2 && DateTime.TryParseExact(args[1], "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
            CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
    {
        watermark = parsed;
    }
    else if (args.Length != 1)
    {
        Console.Error.WriteLine("Usage: --rebuild-job-search [UTC watermark, e.g. 2026-12-30T09:00:00.0000000Z]");
        return 2;
    }
}

var builder = Host.CreateApplicationBuilder(rebuildSearch ? [] : args);
builder.Services.AddIndiaWorksApplication();
builder.Services.AddIndiaWorksInfrastructure(builder.Configuration);
builder.Services.AddHostedService<Worker>();
builder.Services.AddSingleton<JobSearchProjectionRebuildWorker>();
builder.Services.AddSingleton<IndiaWorks.Workers.Workers.JobAlertEvaluationWorker>();
if (!rebuildSearch)
    builder.Services.AddHostedService<ImplementWorker>();

using var host = builder.Build();
if (!rebuildSearch)
{
    await host.RunAsync();
    return 0;
}

using var cancellation = new CancellationTokenSource();
ConsoleCancelEventHandler cancel = (_, e) => { e.Cancel = true; cancellation.Cancel(); };
Console.CancelKeyPress += cancel;
try
{
    var worker = host.Services.GetRequiredService<JobSearchProjectionRebuildWorker>();
    var result = await worker.ExecuteRebuildAsync(new RebuildJobSearchProjectionsCommand(
        WatermarkSinceUtc: watermark, TruncateBeforeRebuild: watermark is null), cancellation.Token);
    if (!result.IsSuccess)
    {
        Console.Error.WriteLine(result.ErrorCode);
        return 1;
    }

    Console.WriteLine($"Job search rebuild committed. Watermark: {result.WatermarkUtc:O}");
    return 0;
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    Console.Error.WriteLine("JOB_SEARCH_REBUILD_CANCELLED");
    return 130;
}
catch (Exception)
{
    Console.Error.WriteLine("JOB_SEARCH_REBUILD_FAILED");
    return 1;
}
finally
{
    Console.CancelKeyPress -= cancel;
}
