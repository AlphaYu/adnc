namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class RedisSortedSetTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    [Fact]
    public void Sorted_set_orders_serialized_values_and_supports_rank_score_and_removal()
    {
        var key = NewKey();
        Assert.Equal(3, Redis.ZAdd(key, new Dictionary<int, double> { [3] = 30, [1] = 10, [2] = 20 }));
        Assert.Equal(3, Redis.ZCard(key));
        Assert.Equal([1, 2, 3], Redis.ZRange<int>(key, 0, -1));
        Assert.Equal(1, Redis.ZRank(key, 2));
        Assert.Equal(20, Redis.ZScore(key, 2));
        Assert.Null(Redis.ZRank(key, 99));
        Assert.Null(Redis.ZScore(key, 99));
        Assert.Equal(1, Redis.ZRem(key, new[] { 2 }));
        Assert.Equal([1, 3], Redis.ZRange<int>(key, 0, -1));
    }

    [Fact]
    public async Task Sorted_set_orders_serialized_values_and_supports_rank_score_and_removal_async()
    {
        var key = NewKey();
        Assert.Equal(3, await Redis.ZAddAsync(key, new Dictionary<int, double> { [3] = 30, [1] = 10, [2] = 20 }));
        Assert.Equal(3, await Redis.ZCardAsync(key));
        Assert.Equal([1, 2, 3], await Redis.ZRangeAsync<int>(key, 0, -1));
        Assert.Equal(1, await Redis.ZRankAsync(key, 2));
        Assert.Equal(20, await Redis.ZScoreAsync(key, 2));
        Assert.Null(await Redis.ZRankAsync(key, 99));
        Assert.Null(await Redis.ZScoreAsync(key, 99));
        Assert.Equal(1, await Redis.ZRemAsync(key, new[] { 2 }));
        Assert.Equal([1, 3], await Redis.ZRangeAsync<int>(key, 0, -1));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZCount_counts_scores_not_lexicographical_members(bool useAsync)
    {
        var key = NewKey();
        await Redis.ZAddAsync(key, new Dictionary<int, double> { [30] = 1, [10] = 2, [20] = 3 });
        var result = useAsync ? await Redis.ZCountAsync(key, 2, 3) : Redis.ZCount(key, 2, 3);
        Assert.Equal(2, result);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ZIncrBy_updates_the_member_inserted_by_ZAdd(bool useAsync)
    {
        var key = NewKey();
        await Redis.ZAddAsync(key, new Dictionary<string, double> { ["member"] = 2 });
        var result = useAsync ? await Redis.ZIncrByAsync(key, "member", 3) : Redis.ZIncrBy(key, "member", 3);
        Assert.Equal(5, result);
        Assert.Equal(1, await Redis.ZCardAsync(key));
        Assert.Equal(5, await Redis.ZScoreAsync(key, "member"));
    }

    [Fact]
    public async Task Lexicographical_count_uses_redis_member_bounds()
    {
        var key = NewKey();
        await Database.SortedSetAddAsync(key, [
            new StackExchange.Redis.SortedSetEntry("a", 0),
            new StackExchange.Redis.SortedSetEntry("b", 0),
            new StackExchange.Redis.SortedSetEntry("c", 0)
        ]);
        Assert.Equal(2, Redis.ZLexCount(key, "a", "b"));
        Assert.Equal(2, await Redis.ZLexCountAsync(key, "a", "b"));
    }
}
