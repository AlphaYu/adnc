namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class RedisListSetTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    [Fact]
    public void List_operations_preserve_order_and_values()
    {
        var key = NewKey();
        Assert.Equal(2, Redis.RPush(key, new[] { "a", "b" }));
        Assert.Equal(3, Redis.LPush(key, new[] { "first" }));
        Assert.Equal(["first", "a", "b"], Redis.LRange<string>(key, 0, -1));
        Assert.Equal("a", Redis.LIndex<string>(key, 1));
        Assert.Equal(3, Redis.LLen(key));
        Assert.Equal(4, Redis.LInsertBefore(key, "a", "before"));
        Assert.Equal(5, Redis.LInsertAfter(key, "a", "after"));
        Assert.True(Redis.LSet(key, 1, "changed"));
        Assert.Equal(1, Redis.LRem(key, 1, "changed"));
        Assert.True(Redis.LTrim(key, 1, -1));
        Assert.Equal("a", Redis.LPop<string>(key));
        Assert.Equal("b", Redis.RPop<string>(key));
        Assert.Equal(["after"], Redis.LRange<string>(key, 0, -1));
    }

    [Fact]
    public async Task List_operations_preserve_order_and_values_async()
    {
        var key = NewKey();
        Assert.Equal(2, await Redis.RPushAsync(key, new[] { "a", "b" }));
        Assert.Equal(3, await Redis.LPushAsync(key, new[] { "first" }));
        Assert.Equal(["first", "a", "b"], await Redis.LRangeAsync<string>(key, 0, -1));
        Assert.Equal("a", await Redis.LIndexAsync<string>(key, 1));
        Assert.Equal(3, await Redis.LLenAsync(key));
        Assert.Equal(4, await Redis.LInsertBeforeAsync(key, "a", "before"));
        Assert.Equal(5, await Redis.LInsertAfterAsync(key, "a", "after"));
        Assert.True(await Redis.LSetAsync(key, 1, "changed"));
        Assert.Equal(1, await Redis.LRemAsync(key, 1, "changed"));
        Assert.True(await Redis.LTrimAsync(key, 1, -1));
        Assert.Equal("a", await Redis.LPopAsync<string>(key));
        Assert.Equal("b", await Redis.RPopAsync<string>(key));
        Assert.Equal(["after"], await Redis.LRangeAsync<string>(key, 0, -1));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PushX_does_not_create_a_missing_list(bool left)
    {
        var key = NewKey();
        var count = left ? Redis.LPushX(key, "value") : Redis.RPushX(key, "value");
        Assert.Equal(0, count);
        Assert.False(Redis.KeyExists(key));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PushX_does_not_create_a_missing_list_async(bool left)
    {
        var key = NewKey();
        var count = left ? await Redis.LPushXAsync(key, "value") : await Redis.RPushXAsync(key, "value");
        Assert.Equal(0, count);
        Assert.False(await Redis.KeyExistsAsync(key));
    }

    [Fact]
    public void Set_operations_handle_duplicates_membership_and_removal()
    {
        var key = NewKey();
        Assert.Equal(2, Redis.SAdd(key, new[] { "a", "b", "a" }, TimeSpan.FromMinutes(1)));
        Assert.Equal(2, Redis.SCard(key));
        Assert.True(Redis.SIsMember(key, "a"));
        Assert.False(Redis.SIsMember(key, "missing"));
        Assert.Equal(["a", "b"], Redis.SMembers<string>(key).Order().ToArray());
        Assert.Contains(Redis.SRandMember<string>(key), x => x is "a" or "b");
        Assert.Equal(1, Redis.SRem(key, new[] { "a" }));
        Assert.Equal("b", Redis.SPop<string>(key));
    }

    [Fact]
    public async Task Set_operations_handle_duplicates_membership_and_removal_async()
    {
        var key = NewKey();
        Assert.Equal(2, await Redis.SAddAsync(key, new[] { "a", "b", "a" }, TimeSpan.FromMinutes(1)));
        Assert.Equal(2, await Redis.SCardAsync(key));
        Assert.True(await Redis.SIsMemberAsync(key, "a"));
        Assert.False(await Redis.SIsMemberAsync(key, "missing"));
        Assert.Equal(["a", "b"], (await Redis.SMembersAsync<string>(key)).Order().ToArray());
        Assert.Contains(await Redis.SRandMemberAsync<string>(key), x => x is "a" or "b");
        Assert.Equal(1, await Redis.SRemAsync(key, new[] { "a" }));
        Assert.Equal("b", await Redis.SPopAsync<string>(key));
    }
}
