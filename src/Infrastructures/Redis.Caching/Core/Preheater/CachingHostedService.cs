namespace Adnc.Infra.Redis.Caching.Core.Preheater;

public class CachingHostedService : BackgroundService
{
    private readonly ICachePreheatable _cachePreheatService;

    public CachingHostedService(ILogger<CachingHostedService> logger, ICacheProvider cacheProvider, ICachePreheatable cachePreheatService)
    {
        _cachePreheatService = cachePreheatService;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) => _cachePreheatService.PreheatAsync();
}
