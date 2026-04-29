using GSS.Application.Interfaces;
using Microsoft.Extensions.Hosting;

namespace GSS.Api.BackgroundServices;

public class IdempotencyPruningService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<IdempotencyPruningService> _logger;
    private readonly TimeSpan _pruneInterval = TimeSpan.FromHours(1);
    private readonly TimeSpan _keyLifetime = TimeSpan.FromHours(24);

    public IdempotencyPruningService(IServiceProvider serviceProvider, ILogger<IdempotencyPruningService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Idempotency Pruning Service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PruneOldKeysAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pruning idempotency keys.");
            }

            await Task.Delay(_pruneInterval, stoppingToken);
        }

        _logger.LogInformation("Idempotency Pruning Service stopped.");
    }

    private async Task PruneOldKeysAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var idempotencyService = scope.ServiceProvider.GetRequiredService<IIdempotencyService>();

        await idempotencyService.PruneOldKeysAsync(_keyLifetime, stoppingToken);
    }
}