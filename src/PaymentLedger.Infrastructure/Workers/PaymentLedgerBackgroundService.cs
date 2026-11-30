using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace PaymentLedger.Infrastructure.Workers;

public sealed class PaymentLedgerBackgroundService(
    IServiceScopeFactory scopeFactory,
    TimeSpan? pollInterval = null) : BackgroundService
{
    private readonly TimeSpan _pollInterval = pollInterval ?? TimeSpan.FromSeconds(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var worker = scope.ServiceProvider.GetRequiredService<WebhookEventWorker>();
                var processed = await worker.ProcessPendingOnceAsync(stoppingToken);

                if (!processed)
                {
                    await Task.Delay(_pollInterval, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch
            {
                await Task.Delay(_pollInterval, stoppingToken);
            }
        }
    }
}
