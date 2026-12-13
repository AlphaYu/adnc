using Adnc.Infra.Redis.Caching.Configurations;
using Adnc.Infra.Redis.Caching.Provider;
using Adnc.Infra.Redis.Configurations;
using Adnc.Infra.Redis.Core.Serialization;
using Adnc.Infra.Redis.Providers.StackExchange;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Adnc.Infra.Redis.Caching.Tests;

public sealed class CacheBloomTests(CacheFixture fixture) : CacheTestBase(fixture), IClassFixture<CacheFixture>
{
    [RedisBloomFact]
    public async Task Bloom_filter_controls_sync_and_async_cache_reads()
    {
        var filter = Key("bloom");
        var included = Key("included");
        var excluded = Key("excluded");
        await Database.BfReserveAsync(filter, 0.000001, 100);
        await Database.BfAddAsync(filter, included);
        await Cache.SetAsync(included, "allowed", TimeSpan.FromMinutes(1));
        await Cache.SetAsync(excluded, "blocked", TimeSpan.FromMinutes(1));

        var provider = new DefaultCachingProvider(
            Services.GetRequiredService<DefaultDatabaseProvider>(),
            Services.GetRequiredService<ISerializer>(),
            Options.Create(new RedisOptions { EnableBloomFilter = true }),
            Options.Create(new CacheOptions
            {
                PenetrationSetting = new CacheOptions.PenetrationOptions
                {
                    Disable = false,
                    BloomFilterSetting = new CacheOptions.BloomFilterSetting { Name = filter }
                }
            }));

        Assert.Equal("allowed", provider.Get<string>(included).Value);
        Assert.Equal("allowed", provider.Get(included, typeof(string)).Value);
        Assert.Equal("allowed", (await provider.GetAsync<string>(included)).Value);
        Assert.False(provider.Get<string>(excluded).HasValue);
        Assert.False(provider.Get(excluded, typeof(string)).HasValue);
        Assert.False((await provider.GetAsync<string>(excluded)).HasValue);
        Assert.Null(await provider.GetAsync(excluded, typeof(string)));
        var calls = 0;
        Assert.False(provider.Get(excluded, () => { calls++; return "loaded"; }, TimeSpan.FromMinutes(1)).HasValue);
        Assert.False((await provider.GetAsync(excluded, () => { calls++; return Task.FromResult("loaded"); }, TimeSpan.FromMinutes(1))).HasValue);
        Assert.Equal(0, calls);
    }
}

public sealed class RedisBloomFactAttribute : FactAttribute
{
    public RedisBloomFactAttribute()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("ADNC_TEST_REDIS_BLOOM"), "true", StringComparison.OrdinalIgnoreCase))
        {
            Skip = "Requires RedisBloom; set ADNC_TEST_REDIS_BLOOM=true to run.";
        }
    }
}
