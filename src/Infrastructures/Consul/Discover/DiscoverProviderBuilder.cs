using Adnc.Infra.Consul.Discover.Balancers;

namespace Adnc.Infra.Consul.Discover;

public class DiscoverProviderBuilder
{
    private readonly DiscoverProvider _discoverProvider = default!;

    public DiscoverProviderBuilder(ConsulClient client)
    {
        ArgumentNullException.ThrowIfNull(client);

        _discoverProvider = new DiscoverProvider(client);
    }

    public DiscoverProviderBuilder WithLoadBalancer(ILoadBalancer balancer)
    {
        ArgumentNullException.ThrowIfNull(balancer);
        _discoverProvider.LoadBalancer = balancer;
        return this;
    }

    public DiscoverProviderBuilder WithServiceName(string serviceName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);
        _discoverProvider.ServiceName = serviceName;
        return this;
    }

    public DiscoverProviderBuilder WithCacheSeconds(uint seconds)
    {
        _discoverProvider.CacheSeconds = seconds;
        return this;
    }

    public DiscoverProviderBuilder WithLogger(ILogger<dynamic> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _discoverProvider.Logger = logger;
        return this;
    }

    public IDiscoverProvider Build()
    {
        if (_discoverProvider.CacheSeconds == 0)
        {
            _discoverProvider.CacheSeconds = 5;
        }

        _discoverProvider.LoadBalancer ??= TypeLoadBalancer.RandomLoad;

        return _discoverProvider;
    }
}
