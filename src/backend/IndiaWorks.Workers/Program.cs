using IndiaWorks.Application;
using IndiaWorks.Infrastructure;
using IndiaWorks.Workers;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddIndiaWorksApplication();
builder.Services.AddIndiaWorksInfrastructure(builder.Configuration);
builder.Services.AddHostedService<Worker>();
builder.Services.AddSingleton<IndiaWorks.Workers.Workers.JobSearchProjectionRebuildWorker>();
builder.Services.AddSingleton<IndiaWorks.Workers.Workers.JobAlertEvaluationWorker>();
builder.Services.AddSingleton<IndiaWorks.Workers.Workers.ImplementWorker>();

var host = builder.Build();
host.Run();
