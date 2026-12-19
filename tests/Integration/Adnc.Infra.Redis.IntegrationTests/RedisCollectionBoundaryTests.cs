namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class RedisCollectionBoundaryTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Missing_list_and_set_items_return_default_without_deserializing_null(bool useAsync)
    {
        var key = NewKey();
        if (useAsync)
        {
            Assert.Null(await Redis.LIndexAsync<string>(key, 0));
            Assert.Null(await Redis.LPopAsync<string>(key));
            Assert.Null(await Redis.RPopAsync<string>(key));
            Assert.Null(await Redis.SPopAsync<string>(key));
            Assert.Equal(0, await Redis.LPopAsync<int>(key));
            Assert.Null(await Redis.LPopAsync<int?>(key));
        }
        else
        {
            Assert.Null(Redis.LIndex<string>(key, 0));
            Assert.Null(Redis.LPop<string>(key));
            Assert.Null(Redis.RPop<string>(key));
            Assert.Null(Redis.SPop<string>(key));
            Assert.Equal(0, Redis.LPop<int>(key));
            Assert.Null(Redis.LPop<int?>(key));
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task PushX_adds_to_an_existing_list_at_the_requested_end(bool useAsync, bool left)
    {
        var key = NewKey();
        await Redis.RPushAsync(key, new[] { "middle" });
        var count = useAsync
            ? left ? await Redis.LPushXAsync(key, "value") : await Redis.RPushXAsync(key, "value")
            : left ? Redis.LPushX(key, "value") : Redis.RPushX(key, "value");
        Assert.Equal(2, count);
        var expected = left ? new[] { "value", "middle" } : new[] { "middle", "value" };
        Assert.Equal(expected, await Redis.LRangeAsync<string>(key, 0, -1));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task List_insert_reports_missing_pivots_without_modifying_values(bool useAsync)
    {
        var key = NewKey();
        await Redis.RPushAsync(key, new[] { "present" });
        if (useAsync)
        {
            Assert.Equal(-1, await Redis.LInsertBeforeAsync(key, "missing", "value"));
            Assert.Equal(-1, await Redis.LInsertAfterAsync(key, "missing", "value"));
        }
        else
        {
            Assert.Equal(-1, Redis.LInsertBefore(key, "missing", "value"));
            Assert.Equal(-1, Redis.LInsertAfter(key, "missing", "value"));
        }
        Assert.Equal(["present"], await Redis.LRangeAsync<string>(key, 0, -1));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Set_delete_without_values_removes_the_key(bool useAsync)
    {
        var key = NewKey();
        await Redis.SAddAsync(key, new[] { "a", "b" });
        var deleted = useAsync ? await Redis.SRemAsync<string>(key) : Redis.SRem<string>(key);
        Assert.Equal(1, deleted);
        Assert.False(await Redis.KeyExistsAsync(key));
        Assert.Equal(0, useAsync ? await Redis.SRemAsync<string>(key) : Redis.SRem<string>(key));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Empty_set_and_list_queries_return_empty_results(bool useAsync)
    {
        var key = NewKey();
        if (useAsync)
        {
            Assert.Equal(0, await Redis.LLenAsync(key));
            Assert.Empty(await Redis.LRangeAsync<string>(key, 0, -1));
            Assert.Equal(0, await Redis.SCardAsync(key));
            Assert.Empty(await Redis.SMembersAsync<string>(key));
        }
        else
        {
            Assert.Equal(0, Redis.LLen(key));
            Assert.Empty(Redis.LRange<string>(key, 0, -1));
            Assert.Equal(0, Redis.SCard(key));
            Assert.Empty(Redis.SMembers<string>(key));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Sorted_set_updates_existing_score_without_adding_a_member(bool useAsync)
    {
        var key = NewKey();
        Assert.Equal(1, await Redis.ZAddAsync(key, new Dictionary<int, double> { [1] = 10 }));
        var added = useAsync
            ? await Redis.ZAddAsync(key, new Dictionary<int, double> { [1] = 20 })
            : Redis.ZAdd(key, new Dictionary<int, double> { [1] = 20 });
        Assert.Equal(0, added);
        Assert.Equal(1, await Redis.ZCardAsync(key));
        Assert.Equal(20, await Redis.ZScoreAsync(key, 1));
    }
}
