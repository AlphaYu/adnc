using StackExchange.Redis;

namespace Adnc.Infra.Redis.Caching.Tests;

public sealed class CacheRetrievalTests(CacheFixture fixture) : CacheTestBase(fixture), IClassFixture<CacheFixture>
{
    private static readonly TimeSpan Expiration = TimeSpan.FromMinutes(1);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Retriever_populates_a_miss_and_is_not_called_on_a_hit(bool useAsync)
    {
        var key = Key("retriever");
        var calls = 0;
        if (useAsync)
        {
            Task<string> Retrieve()
            {
                calls++;
                return Task.FromResult("loaded");
            }

            var first = await Cache.GetAsync(key, Retrieve, Expiration);
            var second = await Cache.GetAsync(key, Retrieve, Expiration);
            Assert.True(first.HasValue);
            Assert.True(second.HasValue);
            Assert.Equal("loaded", first.Value);
            Assert.Equal("loaded", second.Value);
        }
        else
        {
            string Retrieve()
            {
                calls++;
                return "loaded";
            }

            var first = Cache.Get(key, Retrieve, Expiration);
            var second = Cache.Get(key, Retrieve, Expiration);
            Assert.True(first.HasValue);
            Assert.True(second.HasValue);
            Assert.Equal("loaded", first.Value);
            Assert.Equal("loaded", second.Value);
        }
        Assert.Equal(1, calls);
        Assert.Equal("loaded", (await Cache.GetAsync<string>(key)).Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Null_retriever_result_is_a_miss_and_is_not_cached(bool useAsync)
    {
        var key = Key("null-retriever");
        var result = useAsync
            ? await Cache.GetAsync<string?>(key, () => Task.FromResult<string?>(null), Expiration)
            : Cache.Get<string?>(key, () => null, Expiration);
        Assert.False(result.HasValue);
        Assert.True(result.IsNull);
        Assert.False(await Cache.ExistsAsync(key));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Retriever_exception_releases_lock_for_a_later_attempt(bool useAsync)
    {
        var key = Key("retriever-error");
        if (useAsync)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                Cache.GetAsync<string>(key, () => throw new InvalidOperationException("retrieval failed"), Expiration));
            var recovered = await Cache.GetAsync(key, () => Task.FromResult("recovered"), Expiration);
            Assert.Equal("recovered", recovered.Value);
        }
        else
        {
            var error = Assert.Throws<RedisException>(() =>
                Cache.Get<string>(key, () => throw new InvalidOperationException("retrieval failed"), Expiration));
            Assert.IsType<InvalidOperationException>(error.InnerException);
            Assert.Equal("recovered", Cache.Get(key, () => "recovered", Expiration).Value);
        }
    }

    [Fact]
    public async Task Cached_json_null_is_distinct_from_a_missing_key()
    {
        var key = Key("cached-null");
        var missing = Key("missing");
        await Database.StringSetAsync(key, "null", Expiration);
        var cached = await Cache.GetAsync<string>(key);
        var absent = Cache.Get<string>(missing);
        Assert.True(cached.HasValue);
        Assert.True(cached.IsNull);
        Assert.False(absent.HasValue);
        Assert.True(absent.IsNull);
        Assert.Null(await Cache.GetAsync(key, typeof(string)));
        Assert.Null(await Cache.GetAsync(missing, typeof(string)));
        var typedCached = Cache.Get(key, typeof(string));
        var typedMissing = Cache.Get(missing, typeof(string));
        Assert.True(typedCached.HasValue);
        Assert.Null(typedCached.Value);
        Assert.False(typedMissing.HasValue);
        Assert.Null(typedMissing.Value);
    }

    [Fact]
    public async Task Cached_default_value_is_distinct_from_a_missing_value()
    {
        var key = Key("zero");
        var missing = Key("missing-zero");
        Cache.Set(key, 0, Expiration);
        var cached = await Cache.GetAsync<int>(key);
        var absent = await Cache.GetAsync<int>(missing);
        Assert.True(cached.HasValue);
        Assert.Equal(0, cached.Value);
        Assert.False(absent.HasValue);
        Assert.Equal(0, absent.Value);
    }

    [Fact]
    public async Task Concurrent_misses_share_a_retrieval_while_the_lock_is_held()
    {
        var key = Key("concurrent-retriever");
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        async Task<string> Retrieve()
        {
            Interlocked.Increment(ref calls);
            entered.TrySetResult();
            await release.Task;
            return "shared";
        }

        var first = Cache.GetAsync(key, Retrieve, Expiration);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var second = Cache.GetAsync(key, Retrieve, Expiration);
        try
        {
            await Task.Delay(200);
        }
        finally
        {
            release.TrySetResult();
        }
        var results = await Task.WhenAll(first, second);
        Assert.All(results, result => Assert.Equal("shared", result.Value));
        Assert.Equal(1, calls);
    }
}
