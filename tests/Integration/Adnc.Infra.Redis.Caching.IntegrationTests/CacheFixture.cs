using Adnc.Infra.Redis.Providers.StackExchange;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Adnc.Infra.Redis.Caching.IntegrationTests;

public sealed class CacheFixture : IDisposable
{
    private readonly ServiceProvider _services;

    public CacheFixture()
    {
        var overrides = new Dictionary<string, string?>();
        var connectionString = Environment.GetEnvironmentVariable("ADNC_TEST_REDIS_CONNECTION");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            overrides["Redis:Dbconfig:ConnectionString"] = connectionString;
        }

        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .AddInMemoryCollection(overrides)
            .Build();
        _services = new ServiceCollection()
            .AddRedisCachingModule(null, configuration.GetSection("Redis"), configuration.GetSection("Cache"))
            .BuildServiceProvider();
        Cache = _services.GetRequiredService<ICacheProvider>();
        Database = _services.GetRequiredService<DefaultDatabaseProvider>().GetDatabase();
    }

    public ICacheProvider Cache { get; }
    public IDatabase Database { get; }
    public IServiceProvider Services => _services;

    public void Dispose()
    {
        Database.Multiplexer.Dispose();
        _services.Dispose();
    }
}

public abstract class CacheTestBase(CacheFixture fixture) : IAsyncLifetime
{
    private readonly List<RedisKey> _keys = [];
    protected string Prefix { get; } = $"adnc:cache-tests:{{{Guid.NewGuid():N}}}:";
    protected ICacheProvider Cache => fixture.Cache;
    protected IDatabase Database => fixture.Database;
    protected IServiceProvider Services => fixture.Services;

    protected string Key(string suffix)
    {
        var key = Prefix + suffix;
        _keys.Add(key);
        _keys.Add($"adnc:locker:{key}");
        return key;
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        if (_keys.Count > 0)
        {
            await Database.KeyDeleteAsync(_keys.ToArray());
        }
    }
}
