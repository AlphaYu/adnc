using Adnc.Infra.Redis.Caching.Configurations;
using Adnc.Infra.Redis.Caching.Provider;
using Adnc.Infra.Redis.Configurations;
using Adnc.Infra.Redis.Core.Serialization;
using Adnc.Infra.Redis.Providers.StackExchange;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Adnc.Infra.Redis.Caching.IntegrationTests;

public sealed class CacheBloomTests(CacheFixture fixture) : CacheTestBase(fixture), IClassFixture<CacheFixture>
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Disabled_protection_reads_without_bloom_settings(bool bloomEnabled)
    {
        var cacheOptions = new CacheOptions();
        if (bloomEnabled)
        {
            cacheOptions.PenetrationSetting = new CacheOptions.PenetrationOptions { Disable = true };
        }

        var provider = CreateProvider(new RedisOptions { EnableBloomFilter = bloomEnabled }, cacheOptions);
        var key = Key("bloom-disabled");
        var expiration = TimeSpan.FromMinutes(1);
        await Cache.SetAsync(key, "cached", expiration);

        Assert.Equal("cached", provider.Get<string>(key).Value);
        Assert.Equal("cached", provider.Get(key, typeof(string)).Value);
        Assert.Equal("cached", provider.Get(key, () => "unexpected", expiration).Value);
        Assert.Equal("cached", (await provider.GetAsync<string>(key)).Value);
        Assert.Equal("cached", await provider.GetAsync(key, typeof(string)));
        Assert.Equal("cached", (await provider.GetAsync(key, () => Task.FromResult("unexpected"), expiration)).Value);

        Assert.Equal("loaded", provider.Get(Key("bloom-disabled-sync-miss"), () => "loaded", expiration).Value);
        Assert.Equal("loaded", (await provider.GetAsync(Key("bloom-disabled-async-miss"), () => Task.FromResult("loaded"), expiration)).Value);
    }

    [Theory]
    [InlineData("penetration")]
    [InlineData("filter")]
    [InlineData("name")]
    public async Task Enabled_protection_reports_missing_configuration_for_all_reads(string missing)
    {
        var options = new CacheOptions();
        if (missing != "penetration")
        {
            options.PenetrationSetting = new CacheOptions.PenetrationOptions();
            if (missing == "name")
            {
                options.PenetrationSetting.BloomFilterSetting = new CacheOptions.BloomFilterSetting();
            }
        }

        var provider = CreateProvider(new RedisOptions { EnableBloomFilter = true }, options);
        var key = Key("bloom-missing-config");
        var expiration = TimeSpan.FromMinutes(1);
        var expected = missing == "penetration" ? "PenetrationSetting" : "BloomFilterSetting.Name";

        Assert.Contains(expected, Assert.Throws<InvalidOperationException>(() => provider.Get<string>(key)).Message);
        Assert.Contains(expected, Assert.Throws<InvalidOperationException>(() => provider.Get(key, typeof(string))).Message);
        Assert.Contains(expected, Assert.Throws<InvalidOperationException>(() => provider.Get(key, () => "value", expiration)).Message);
        Assert.Contains(expected, (await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetAsync<string>(key))).Message);
        Assert.Contains(expected, (await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetAsync(key, typeof(string)))).Message);
        Assert.Contains(expected, (await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetAsync(key, () => Task.FromResult("value"), expiration))).Message);
    }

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

    private DefaultCachingProvider CreateProvider(RedisOptions redisOptions, CacheOptions cacheOptions) =>
        new(Services.GetRequiredService<DefaultDatabaseProvider>(),
            Services.GetRequiredService<ISerializer>(),
            Options.Create(redisOptions),
            Options.Create(cacheOptions));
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
