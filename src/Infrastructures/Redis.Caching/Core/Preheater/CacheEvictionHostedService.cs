namespace Adnc.Infra.Redis.Caching.Core.Preheater;

public sealed class CacheEvictionHostedService(ILogger<CacheEvictionHostedService> logger, ICacheProvider cacheProvider) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retryDelayMs = Math.Max(1000, cacheProvider.CacheOptions.Value.LockMs);
        const int pollDelayMs = 100;
        var queue = LocalVariables.Instance.Queue;

        while (!stoppingToken.IsCancellationRequested)
        {
            var count = queue.Count;
            for (var i = 0; i < count && !stoppingToken.IsCancellationRequested; i++)
            {
                if (!queue.TryDequeue(out var model))
                {
                    break;
                }

                if (model.CacheKeys.IsNullOrEmpty())
                {
                    continue;
                }

                if (DateTime.UtcNow < model.NotBeforeUtc)
                {
                    queue.Enqueue(model);
                    continue;
                }

                try
                {
                    await cacheProvider.RemoveAllAsync(model.CacheKeys);
                }
                catch (Exception ex)
                {
                    model.NotBeforeUtc = DateTime.UtcNow.AddMilliseconds(retryDelayMs);
                    queue.Enqueue(model);
                    logger.LogError(ex, "Cache removal retry failed for {CacheKeys}.", string.Join(",", model.CacheKeys));
                }
            }

            await Task.Delay(pollDelayMs, stoppingToken);
        }
    }
}
