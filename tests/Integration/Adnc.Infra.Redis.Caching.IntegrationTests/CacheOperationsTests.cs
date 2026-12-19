using Adnc.Infra.Redis.Caching.Provider;

namespace Adnc.Infra.Redis.Caching.IntegrationTests;

public sealed class CacheOperationsTests(CacheFixture fixture) : CacheTestBase(fixture), IClassFixture<CacheFixture>
{
    private static readonly TimeSpan Expiration = TimeSpan.FromMinutes(1);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Set_get_exists_and_remove_preserve_values(bool useAsync)
    {
        var key = Key("single");
        Assert.False(await Cache.ExistsAsync(key));
        Assert.False((await Cache.GetAsync<string>(key)).HasValue);
        var value = new CacheItem(42, "hello");
        if (useAsync)
        {
            await Cache.SetAsync(key, value, Expiration);
            Assert.True(await Cache.ExistsAsync(key));
            var result = await Cache.GetAsync<CacheItem>(key);
            Assert.True(result.HasValue);
            Assert.Equal(value, result.Value);
            Assert.Equal(value, await Cache.GetAsync(key, typeof(CacheItem)));
            await Cache.RemoveAsync(key);
            await Cache.RemoveAsync(key);
        }
        else
        {
            Cache.Set(key, value, Expiration);
            Assert.True(Cache.Exists(key));
            var result = Cache.Get<CacheItem>(key);
            Assert.True(result.HasValue);
            Assert.Equal(value, result.Value);
            Cache.Remove(key);
            Cache.Remove(key);
        }
        Assert.False(Cache.Exists(key));
        Assert.False((await Cache.GetAsync<CacheItem>(key)).HasValue);
        Assert.Null(await Cache.GetAsync(key, typeof(CacheItem)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TrySet_does_not_replace_an_existing_value(bool useAsync)
    {
        var key = Key("try-set");
        if (useAsync)
        {
            Assert.True(await Cache.TrySetAsync(key, "first", Expiration));
            Assert.False(await Cache.TrySetAsync(key, "second", Expiration));
        }
        else
        {
            Assert.True(Cache.TrySet(key, "first", Expiration));
            Assert.False(Cache.TrySet(key, "second", Expiration));
        }
        Assert.Equal("first", (await Cache.GetAsync<string>(key)).Value);
    }

    [Fact]
    public async Task Concurrent_TrySet_has_one_winner()
    {
        var key = Key("try-set-race");
        var results = await Task.WhenAll(Enumerable.Range(0, 12).Select(i => Cache.TrySetAsync(key, i, Expiration)));
        Assert.Single(results, success => success);
        Assert.True((await Cache.GetAsync<int>(key)).HasValue);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SetAll_and_RemoveAll_handle_multiple_keys(bool useAsync)
    {
        var first = Key("batch-1");
        var second = Key("batch-2");
        var missing = Key("batch-missing");
        var values = new Dictionary<string, int> { [first] = 10, [second] = 20 };
        if (useAsync)
        {
            await Cache.SetAllAsync(values, Expiration);
        }
        else
        {
            Cache.SetAll(values, Expiration);
        }
        Assert.Equal(10, (await Cache.GetAsync<int>(first)).Value);
        Assert.Equal(20, (await Cache.GetAsync<int>(second)).Value);
        if (useAsync)
        {
            await Cache.RemoveAllAsync([first, second, missing]);
        }
        else
        {
            Cache.RemoveAll([first, second, missing]);
        }
        Assert.False(await Cache.ExistsAsync(first));
        Assert.False(await Cache.ExistsAsync(second));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RemoveByPrefix_only_deletes_matching_test_keys(bool useAsync)
    {
        var first = Key("group:first");
        var second = Key("group:second");
        var other = Key("other");
        await Cache.SetAsync(first, "one", Expiration);
        await Cache.SetAsync(second, "two", Expiration);
        await Cache.SetAsync(other, "keep", Expiration);
        if (useAsync)
        {
            await Cache.RemoveByPrefixAsync(Prefix + "group:");
        }
        else
        {
            Cache.RemoveByPrefix(Prefix + "group:");
        }
        Assert.False(await Cache.ExistsAsync(first));
        Assert.False(await Cache.ExistsAsync(second));
        Assert.Equal("keep", (await Cache.GetAsync<string>(other)).Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Batch_and_prefix_reads_preserve_hits_nulls_and_misses(bool useAsync)
    {
        var provider = Assert.IsType<DefaultCachingProvider>(Cache);
        var first = Key("read:first");
        var cachedNull = Key("read:null");
        var missing = Key("read:missing");
        await Cache.SetAsync(first, "value", Expiration);
        await Database.StringSetAsync(cachedNull, "null", Expiration);

        var all = useAsync
            ? await provider.GetAllAsync<string>([first, cachedNull, missing])
            : provider.GetAll<string>([first, cachedNull, missing]);
        Assert.Equal(3, all.Count);
        Assert.Equal("value", all[first].Value);
        Assert.True(all[cachedNull].HasValue);
        Assert.Null(all[cachedNull].Value);
        Assert.False(all[missing].HasValue);

        var byPrefix = useAsync
            ? await provider.GetByPrefixAsync<string>(Prefix + "read:")
            : provider.GetByPrefix<string>(Prefix + "read:");
        Assert.Equal(2, byPrefix.Count);
        Assert.Equal("value", byPrefix[first].Value);
        Assert.True(byPrefix[cachedNull].HasValue);
        Assert.Null(byPrefix[cachedNull].Value);
        Assert.Equal(2, useAsync ? await provider.GetCountAsync(Prefix + "read:") : provider.GetCount(Prefix + "read:"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Expiration_read_handles_existing_and_missing_keys(bool useAsync)
    {
        var provider = Assert.IsType<DefaultCachingProvider>(Cache);
        var key = Key("ttl-read");
        var missing = Key("ttl-missing");
        await Cache.SetAsync(key, "value", Expiration);
        var ttl = useAsync ? await provider.GetExpirationAsync(key) : provider.GetExpiration(key);
        var missingTtl = useAsync ? await provider.GetExpirationAsync(missing) : provider.GetExpiration(missing);
        Assert.InRange(ttl, TimeSpan.FromSeconds(1), Expiration);
        Assert.Equal(TimeSpan.Zero, missingTtl);
    }

    public sealed record CacheItem(int Id, string Name);
}
