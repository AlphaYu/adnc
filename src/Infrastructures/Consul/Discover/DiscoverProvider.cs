using System.Collections.Concurrent;
using Adnc.Infra.Consul.Discover.Balancers;
using Microsoft.Extensions.Caching.Memory;

namespace Adnc.Infra.Consul.Discover;

internal sealed class DiscoverProvider : IDiscoverProvider
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> _serviceLocks = new(StringComparer.OrdinalIgnoreCase);

    private static readonly IMemoryCache _memoryCache = new MemoryCache(Options.Create(new MemoryCacheOptions
    {
        CompactionPercentage = 0.05,
        ExpirationScanFrequency = new TimeSpan(0, 0, 1),
    }));

    private readonly ConsulClient _consulClient = default!;

    internal DiscoverProvider(ConsulClient client)
    {
        _consulClient = client;
    }

    internal string ServiceName { get; set; } = string.Empty;
    internal ILoadBalancer LoadBalancer { get; set; } = default!;
    internal uint CacheSeconds { get; set; } = 5;
    internal ILogger<dynamic> Logger { get; set; } = default!;

    public async Task<IList<string>> GetAllHealthServicesAsync(CancellationToken cancellationToken = default)
    {
        var serviceAddressCacheKey = $"service_consul_{ServiceName}";
        var healthAddresses = _memoryCache.Get<List<string>>(serviceAddressCacheKey);
        if (healthAddresses is not null && healthAddresses.Count > 0)
        {
            return healthAddresses;
        }

        var serviceLock = _serviceLocks.GetOrAdd(ServiceName, static _ => new SemaphoreSlim(1, 1));
        await serviceLock.WaitAsync(cancellationToken);
        try
        {
            Logger?.LogDebug("SemaphoreSlim=true,{serviceAddressCacheKey}", serviceAddressCacheKey);
            healthAddresses = _memoryCache.Get<List<string>>(serviceAddressCacheKey);
            if (healthAddresses is not null && healthAddresses.Count > 0)
            {
                return healthAddresses;
            }

            var query = await _consulClient.Health.Service(ServiceName, string.Empty, true, cancellationToken);
            if (query is not null && query.Response.IsNotNullOrEmpty())
            {
                var entryOptions = new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(CacheSeconds)
                };
                healthAddresses = query.Response.Select(entry => $"{entry.Service.Address}:{entry.Service.Port}").ToList();
                _memoryCache.Set(serviceAddressCacheKey, healthAddresses, entryOptions);
            }
            return healthAddresses ?? [];
        }
        finally
        {
            serviceLock.Release();
        }
    }

    public async Task<string> GetSingleHealthServiceAsync(CancellationToken cancellationToken = default)
    {
        var serviceList = await GetAllHealthServicesAsync(cancellationToken);
        var service = LoadBalancer.Resolve(serviceList);
        Logger?.LogDebug("service-address:{service}", service);
        return service;
    }
}
