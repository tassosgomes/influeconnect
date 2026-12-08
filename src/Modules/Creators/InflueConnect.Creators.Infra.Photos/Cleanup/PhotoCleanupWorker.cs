using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using InflueConnect.Creators.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InflueConnect.Creators.Infra.Photos.Cleanup;

public sealed class PhotoCleanupWorker(
    IServiceScopeFactory scopes, TimeProvider clock, ILogger<PhotoCleanupWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5), clock);
        var nextSweep = clock.GetUtcNow();
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var cleanup = scope.ServiceProvider.GetRequiredService<PhotoCleanup>();
                await cleanup.DeleteReplacedAsync(stoppingToken);
                var now = clock.GetUtcNow();
                if (now >= nextSweep)
                {
                    await cleanup.DeleteExpiredAsync(now.AddDays(-1), stoppingToken);
                    nextSweep = now.AddDays(1);
                }
            }
            catch (Exception ex) when (ex is PhotoStorageException or NpgsqlException or DbUpdateException)
            {
                logger.LogWarning("Photo cleanup failed and will retry.");
            }
        }
    }
}
