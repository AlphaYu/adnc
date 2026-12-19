using Adnc.Infra.Redis.Providers.StackExchange;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class RedisFixture : IDisposable
{
    private readonly ServiceProvider _services;

    public RedisFixture()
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
            .AddRedisModule(configuration.GetSection("Redis"))
            .BuildServiceProvider();
        Database = _services.GetRequiredService<DefaultDatabaseProvider>().GetDatabase();
        Provider = _services.GetRequiredService<IRedisProvider>();
        Locker = _services.GetRequiredService<IDistributedLocker>();
    }

    public IRedisProvider Provider { get; }

    public IDatabase Database { get; }

    public IDistributedLocker Locker { get; }

    public void Dispose()
    {
        Database.Multiplexer.Dispose();
        _services.Dispose();
    }
}

public abstract class RedisTestBase(RedisFixture fixture) : IAsyncLifetime
{
    private readonly List<RedisKey> _keys = [];
    private readonly string _keyPrefix = $"adnc:tests:{{{Guid.NewGuid():N}}}:";

    protected IRedisProvider Redis => fixture.Provider;

    protected IDatabase Database => fixture.Database;

    protected string NewKey()
    {
        var key = $"{_keyPrefix}{Guid.NewGuid():N}";
        _keys.Add(key);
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
