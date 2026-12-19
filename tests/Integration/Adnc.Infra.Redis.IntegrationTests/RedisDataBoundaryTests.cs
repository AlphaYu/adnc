using StackExchange.Redis;

namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class RedisDataBoundaryTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Bitmap_batch_operations_accept_empty_and_duplicate_offsets(bool useAsync)
    {
        var key = NewKey();
        if (useAsync)
        {
            Assert.Empty(await Redis.StringGetBitAsync(key, Array.Empty<long>()));
            Assert.Empty(await Redis.StringSetBitAsync(key, Array.Empty<long>(), true));
            Assert.Equal([false, true], await Redis.StringSetBitAsync(key, new long[] { 4, 4 }, true));
            Assert.Equal([true, true], await Redis.StringGetBitAsync(key, new long[] { 4, 4 }));
        }
        else
        {
            Assert.Empty(Redis.StringGetBit(key, Array.Empty<long>()));
            Assert.Empty(Redis.StringSetBit(key, Array.Empty<long>(), true));
            Assert.Equal([false, true], Redis.StringSetBit(key, new long[] { 4, 4 }, true));
            Assert.Equal([true, true], Redis.StringGetBit(key, new long[] { 4, 4 }));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Wrong_redis_key_type_is_not_reported_as_a_success(bool useAsync)
    {
        var key = NewKey();
        Assert.True(await Redis.HSetAsync(key, "field", "value"));
        if (useAsync)
        {
            await Assert.ThrowsAsync<RedisServerException>(() => Redis.StringGetAsync(key));
        }
        else
        {
            Assert.Throws<RedisServerException>(() => Redis.StringGet(key));
        }
    }

    [Fact]
    public async Task Script_errors_are_propagated_to_the_caller()
    {
        await Assert.ThrowsAsync<RedisServerException>(async () =>
        {
            await Redis.ScriptEvaluateAsync("return redis.error_reply('intentional test error')", Array.Empty<RedisKey>(), Array.Empty<RedisValue>());
        });
    }

    [Fact]
    public async Task List_and_set_round_trip_structured_values()
    {
        var listKey = NewKey();
        var setKey = NewKey();
        var value = new TestValue(42, "hello");
        Assert.Equal(1, await Redis.RPushAsync(listKey, new[] { value }));
        Assert.Equal(value, Redis.LPop<TestValue>(listKey));
        Assert.Equal(1, Redis.SAdd(setKey, new[] { value }));
        Assert.True(await Redis.SIsMemberAsync(setKey, value));
        Assert.Equal(value, await Redis.SPopAsync<TestValue>(setKey));
    }

    [Fact]
    public async Task Json_null_members_are_preserved_in_collections()
    {
        var listKey = NewKey();
        var setKey = NewKey();
        var sortedSetKey = NewKey();
        await Redis.RPushAsync<string?>(listKey, ["present", null]);
        await Redis.SAddAsync<string?>(setKey, [null, "present"]);
        await Database.SortedSetAddAsync(sortedSetKey, System.Text.Encoding.UTF8.GetBytes("null"), 1);

        Assert.Equal(new string?[] { "present", null }, await Redis.LRangeAsync<string>(listKey, 0, -1));
        var members = await Redis.SMembersAsync<string>(setKey);
        Assert.Contains("present", members);
        Assert.Contains(members, value => value is null);
        Assert.Null(Assert.Single(await Redis.ZRangeAsync<string>(sortedSetKey, 0, -1)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sorted_set_empty_key_has_no_entries(bool useAsync)
    {
        var key = NewKey();
        if (useAsync)
        {
            Assert.Equal(0, await Redis.ZCardAsync(key));
            Assert.Empty(await Redis.ZRangeAsync<int>(key, 0, -1));
            Assert.Null(await Redis.ZRankAsync(key, 1));
            Assert.Null(await Redis.ZScoreAsync(key, 1));
        }
        else
        {
            Assert.Equal(0, Redis.ZCard(key));
            Assert.Empty(Redis.ZRange<int>(key, 0, -1));
            Assert.Null(Redis.ZRank(key, 1));
            Assert.Null(Redis.ZScore(key, 1));
        }
    }

    public sealed record TestValue(int Id, string Name);
}
