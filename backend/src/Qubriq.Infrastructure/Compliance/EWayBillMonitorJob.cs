using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Qubriq.Application.Compliance.Interfaces;

namespace Qubriq.Infrastructure.Compliance;

public class EWayBillMonitorJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EWayBillMonitorJob> _logger;

    public EWayBillMonitorJob(IServiceScopeFactory scopeFactory, ILogger<EWayBillMonitorJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IEWayBillService>();
                var raised = await service.EvaluateActiveBillsAsync(stoppingToken);
                if (raised > 0)
                {
                    _logger.LogInformation("EWayBillMonitorJob raised {Count} new compliance alerts.", raised);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Error in EWayBillMonitorJob");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}
