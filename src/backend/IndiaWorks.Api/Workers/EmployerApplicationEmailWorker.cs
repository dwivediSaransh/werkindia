using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Infrastructure.Notifications;
using Microsoft.Extensions.Options;
namespace IndiaWorks.Api.Workers;
public sealed class EmployerApplicationEmailWorker(IServiceScopeFactory scopes,IOptions<EmployerEmailOptions> options,ILogger<EmployerApplicationEmailWorker> logger) : BackgroundService
{
 protected override async Task ExecuteAsync(CancellationToken stoppingToken)
 {
  while(!stoppingToken.IsCancellationRequested)
  {
   if(options.Value.Enabled)
   {
    try{for(var i=0;i<16;i++){await using var scope=scopes.CreateAsyncScope();if(!await scope.ServiceProvider.GetRequiredService<EmployerApplicationEmailDispatcher>().DispatchOneAsync(stoppingToken))break;}}
    catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){break;}
    catch{logger.LogError("Employer application email queue cycle failed; durable notifications remain available for retry.");}
   }
   try{await Task.Delay(TimeSpan.FromSeconds(3),stoppingToken);}catch(OperationCanceledException){break;}
  }
 }
}
