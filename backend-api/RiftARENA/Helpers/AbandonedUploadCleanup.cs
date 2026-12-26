using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace RiftArena.Helpers;

/// <summary>
/// Every hour, deletes the uploads that were never used as a poster within a day
/// (<see cref="ImageStore.AbandonedAfter"/>), so images uploaded and left behind don't pile up.
/// </summary>
public class AbandonedUploadCleanup(IServiceScopeFactory scopes, ILogger<AbandonedUploadCleanup> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // The build starts the app to write openapi.json; there is no database then.
        if (Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider")
            return;

        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var deleted = scope.ServiceProvider.GetRequiredService<IImageStore>().DeleteAbandoned(ImageStore.AbandonedAfter);
                if (deleted > 0)
                    logger.LogInformation("Deleted {Count} uploaded images that were never used as a poster.", deleted);
            }
            catch (Exception ex)
            {
                // Try again next time: the database may be unreachable for now.
                logger.LogWarning(ex, "Could not delete abandoned uploads.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
