namespace Adnc.Infra.Redis.Caching.IntegrationTests;

public sealed class CacheExpirationAndValidationTests(CacheFixture fixture) : CacheTestBase(fixture), IClassFixture<CacheFixture>
{
    private static readonly TimeSpan Expiration = TimeSpan.FromMinutes(1);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Set_applies_the_requested_expiration(bool useAsync)
    {
        var key = Key("set-ttl");
        if (useAsync)
        {
            await Cache.SetAsync(key, "value", TimeSpan.FromSeconds(30));
        }
        else
        {
            Cache.Set(key, "value", TimeSpan.FromSeconds(30));
        }
        var ttl = await Database.KeyTimeToLiveAsync(key);
        Assert.NotNull(ttl);
        Assert.InRange(ttl.Value, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task KeyExpire_updates_existing_keys_without_touching_other_keys(bool useAsync)
    {
        var first = Key("expire-first");
        var second = Key("expire-second");
        var missing = Key("expire-missing");
        var other = Key("expire-other");
        await Cache.SetAllAsync(new Dictionary<string, string>
        {
            [first] = "one",
            [second] = "two",
            [other] = "keep"
        }, Expiration);
        if (useAsync)
        {
            await Cache.KeyExpireAsync([first, second, missing], 2);
        }
        else
        {
            Cache.KeyExpire([first, second, missing], 2);
        }
        var firstTtl = await Database.KeyTimeToLiveAsync(first);
        var secondTtl = await Database.KeyTimeToLiveAsync(second);
        var otherTtl = await Database.KeyTimeToLiveAsync(other);
        Assert.NotNull(firstTtl);
        Assert.NotNull(secondTtl);
        Assert.NotNull(otherTtl);
        Assert.InRange(firstTtl.Value, TimeSpan.Zero, TimeSpan.FromSeconds(2));
        Assert.InRange(secondTtl.Value, TimeSpan.Zero, TimeSpan.FromSeconds(2));
        Assert.True(otherTtl.Value > TimeSpan.FromSeconds(10));

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (await Cache.ExistsAsync(first) || await Cache.ExistsAsync(second))
        {
            Assert.True(DateTime.UtcNow < deadline, "Keys did not expire within ten seconds.");
            await Task.Delay(100);
        }
        Assert.True(await Cache.ExistsAsync(other));
        Assert.False(await Cache.ExistsAsync(missing));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task KeyExpire_with_nonpositive_seconds_removes_the_key(int seconds)
    {
        var key = Key("expire-immediately");
        await Cache.SetAsync(key, "value", Expiration);

        Cache.KeyExpire([key], seconds);

        Assert.False(await Cache.ExistsAsync(key));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Empty_keys_are_rejected(string key)
    {
        Assert.ThrowsAny<ArgumentException>(() => Cache.Get<string>(key));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Cache.GetAsync<string>(key));
        Assert.ThrowsAny<ArgumentException>(() => Cache.Set(key, "value", Expiration));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Cache.SetAsync(key, "value", Expiration));
        Assert.ThrowsAny<ArgumentException>(() => Cache.RemoveByPrefix(key));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Cache.RemoveByPrefixAsync(key));
    }

    [Fact]
    public async Task Null_values_and_nonpositive_expirations_are_rejected()
    {
        var key = Key("validation");
        Assert.Throws<ArgumentNullException>(() => Cache.Set<string?>(key, null, Expiration));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Cache.SetAsync<string?>(key, null, Expiration));
        Assert.ThrowsAny<ArgumentException>(() => Cache.Set(key, "value", TimeSpan.Zero));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Cache.TrySetAsync(key, "value", TimeSpan.FromSeconds(-1)));
        Assert.False(await Cache.ExistsAsync(key));
    }

    [Fact]
    public async Task Empty_batches_are_rejected()
    {
        Assert.ThrowsAny<ArgumentException>(() => Cache.SetAll(new Dictionary<string, string>(), Expiration));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Cache.SetAllAsync(new Dictionary<string, string>(), Expiration));
        Assert.ThrowsAny<ArgumentException>(() => Cache.RemoveAll([]));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Cache.RemoveAllAsync([]));
        Assert.ThrowsAny<ArgumentException>(() => Cache.KeyExpire([], 5));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Cache.KeyExpireAsync([], 5));
    }

    [Fact]
    public async Task Malformed_cached_json_throws_without_calling_the_retriever()
    {
        var key = Key("malformed-json");
        await Database.StringSetAsync(key, "{invalid", Expiration);
        var calls = 0;
        string Retrieve()
        {
            calls++;
            return "replacement";
        }

        Assert.Throws<System.Text.Json.JsonException>(() => Cache.Get(key, Retrieve, Expiration));
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() =>
            Cache.GetAsync(key, () => Task.FromResult(Retrieve()), Expiration));
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => Cache.GetAsync(key, typeof(string)));
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task TrySet_rejects_null_values_and_nonpositive_ttl_in_both_paths()
    {
        var key = Key("try-set-validation");
        Assert.Throws<ArgumentNullException>(() => Cache.TrySet<string?>(key, null, Expiration));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Cache.TrySetAsync<string?>(key, null, Expiration));
        Assert.ThrowsAny<ArgumentException>(() => Cache.TrySet(key, "value", TimeSpan.Zero));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Cache.TrySetAsync(key, "value", TimeSpan.Zero));
        Assert.False(await Cache.ExistsAsync(key));
    }
}
