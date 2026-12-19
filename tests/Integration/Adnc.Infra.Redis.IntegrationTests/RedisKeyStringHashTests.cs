namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class RedisKeyStringHashTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    [Fact]
    public void Keys_and_strings_support_conditions_expiration_and_ranges()
    {
        var key = NewKey();
        Assert.False(Redis.KeyExists(key));
        Assert.True(Redis.StringSet(key, "hello"));
        Assert.False(Redis.StringSet(key, "ignored", when: "nx"));
        Assert.True(Redis.StringSet(key, "world", when: "xx"));
        Assert.Equal("world", Redis.StringGet(key));
        Assert.Equal(5, Redis.StringLen(key));
        Assert.Equal("orl", Redis.StringGetRange(key, 1, 3));
        Assert.Equal(5, Redis.StringSetRange(key, 1, "A"));
        Assert.Equal("wArld", Redis.StringGet(key));
        Assert.True(Redis.KeyExpire(key, 60));
        Assert.InRange(Redis.TTL(key), 0, 60);
        Assert.True(Redis.KeyDel(key));
        Assert.False(Redis.KeyDel(key));
        Assert.False(Redis.KeyExists(key));
    }

    [Fact]
    public async Task Keys_and_strings_support_async_conditions_expiration_and_ranges()
    {
        var key = NewKey();
        Assert.False(await Redis.KeyExistsAsync(key));
        Assert.True(await Redis.StringSetAsync(key, "hello"));
        Assert.False(await Redis.StringSetAsync(key, "ignored", when: "nx"));
        Assert.True(await Redis.StringSetAsync(key, "world", when: "xx"));
        Assert.Equal("world", await Redis.StringGetAsync(key));
        Assert.Equal(5, await Redis.StringLenAsync(key));
        Assert.Equal("orl", await Redis.StringGetRangeAsync(key, 1, 3));
        Assert.Equal(5, await Redis.StringSetRangeAsync(key, 1, "A"));
        Assert.Equal("wArld", await Redis.StringGetAsync(key));
        Assert.True(await Redis.KeyExpireAsync(key, 60));
        Assert.InRange(await Redis.TTLAsync(key), 0, 60);
        Assert.True(await Redis.KeyDelAsync(key));
        Assert.False(await Redis.KeyDelAsync(key));
        Assert.False(await Redis.KeyExistsAsync(key));
    }

    [Fact]
    public async Task Counters_handle_positive_negative_and_fractional_increments()
    {
        var integer = NewKey();
        var fractional = NewKey();
        Assert.Equal(2, Redis.IncrBy(integer, 2));
        Assert.Equal(1, await Redis.IncrByAsync(integer, -1));
        Assert.Equal(1.25, Redis.IncrByFloat(fractional, 1.25), 6);
        Assert.Equal(0.75, await Redis.IncrByFloatAsync(fractional, -0.5), 6);
    }

    [Fact]
    public async Task Strings_reject_blank_keys_in_sync_and_async_calls()
    {
        Assert.Throws<ArgumentException>(() => Redis.StringSet(" ", "value"));
        await Assert.ThrowsAsync<ArgumentException>(() => Redis.StringSetAsync(" ", "value"));
    }

    [Fact]
    public void Hash_operations_preserve_fields_and_return_values()
    {
        var key = NewKey();
        Assert.True(Redis.HMSet(key, new Dictionary<string, string> { ["a"] = "1", ["b"] = "2" }, TimeSpan.FromMinutes(1)));
        Assert.True(Redis.HSet(key, "c", "3"));
        Assert.False(Redis.HSet(key, "c", "4"));
        Assert.True(Redis.HExists(key, "a"));
        Assert.Equal("4", Redis.HGet(key, "c"));
        Assert.Equal(3, Redis.HLen(key));
        Assert.Equal(3, Redis.HIncrBy(key, "a", 2));
        Assert.Equal("3", Redis.HMGet(key, ["a", "b"])["a"]);
        Assert.Equal(3, Redis.HGetAll(key).Count);
        Assert.Equal(["a", "b", "c"], Redis.HKeys(key).Order().ToArray());
        Assert.Equal(["2", "3", "4"], Redis.HVals(key).Order().ToArray());
        Assert.InRange(Redis.TTL(key), 0, 60);
        Assert.Equal(1, Redis.HDel(key, ["b"]));
        Assert.False(Redis.HExists(key, "b"));
    }

    [Fact]
    public async Task Hash_operations_preserve_fields_and_return_values_async()
    {
        var key = NewKey();
        Assert.True(await Redis.HMSetAsync(key, new Dictionary<string, string> { ["a"] = "1", ["b"] = "2" }, TimeSpan.FromMinutes(1)));
        Assert.True(await Redis.HSetAsync(key, "c", "3"));
        Assert.False(await Redis.HSetAsync(key, "c", "4"));
        Assert.True(await Redis.HExistsAsync(key, "a"));
        Assert.Equal("4", await Redis.HGetAsync(key, "c"));
        Assert.Equal(3, await Redis.HLenAsync(key));
        Assert.Equal(3, await Redis.HIncrByAsync(key, "a", 2));
        Assert.Equal("3", (await Redis.HMGetAsync(key, ["a", "b"]))["a"]);
        Assert.Equal(3, (await Redis.HGetAllAsync(key)).Count);
        Assert.Equal(["a", "b", "c"], (await Redis.HKeysAsync(key)).Order().ToArray());
        Assert.Equal(["2", "3", "4"], (await Redis.HValsAsync(key)).Order().ToArray());
        Assert.InRange(await Redis.TTLAsync(key), 0, 60);
        Assert.Equal(1, await Redis.HDelAsync(key, ["b"]));
        Assert.False(await Redis.HExistsAsync(key, "b"));
    }
}
