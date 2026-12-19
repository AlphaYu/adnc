using StackExchange.Redis;

namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class RedisBitmapAndScriptTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    [Fact]
    public void Bitmap_operations_return_previous_and_current_values()
    {
        var key = NewKey();
        Assert.False(Redis.StringGetBit(key, 1));
        Assert.False(Redis.StringSetBit(key, 1, true));
        Assert.True(Redis.StringGetBit(key, 1));
        Assert.Equal([false, false], Redis.StringSetBit(key, new long[] { 2, 3 }, true));
        Assert.Equal([true, true, true, false], Redis.StringGetBit(key, new long[] { 1, 2, 3, 4 }));
        Assert.True(Redis.StringSetBit(key, 1, false));
    }

    [Fact]
    public async Task Bitmap_operations_return_previous_and_current_values_async()
    {
        var key = NewKey();
        Assert.False(await Redis.StringGetBitAsync(key, 1));
        Assert.False(await Redis.StringSetBitAsync(key, 1, true));
        Assert.True(await Redis.StringGetBitAsync(key, 1));
        Assert.Equal([false, false], await Redis.StringSetBitAsync(key, new long[] { 2, 3 }, true));
        Assert.Equal([true, true, true, false], await Redis.StringGetBitAsync(key, new long[] { 1, 2, 3, 4 }));
        Assert.True(await Redis.StringSetBitAsync(key, 1, false));
    }

    [Fact]
    public async Task Scripts_support_redis_keys_values_and_named_parameters()
    {
        var key = NewKey();
        RedisResult first = await Redis.ScriptEvaluateAsync(
            "return redis.call('SET', KEYS[1], ARGV[1])",
            new RedisKey[] { key }, new RedisValue[] { "first" });
        Assert.Equal("OK", (string?)first);
        RedisResult second = await Redis.ScriptEvaluateAsync(
            "return redis.call('GET', @key)", new { key = (RedisKey)key });
        Assert.Equal("first", (string?)second);
    }
}
