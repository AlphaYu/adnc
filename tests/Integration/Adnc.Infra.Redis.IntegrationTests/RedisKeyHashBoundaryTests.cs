namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class RedisKeyHashBoundaryTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Set_conditions_cover_missing_and_existing_keys(bool useAsync)
    {
        var key = NewKey();
        if (useAsync)
        {
            Assert.False(await Redis.StringSetAsync(key, "xx", when: "xx"));
            Assert.True(await Redis.StringSetAsync(key, "first", when: "nx"));
            Assert.False(await Redis.StringSetAsync(key, "second", when: "nx"));
            Assert.Equal("first", await Redis.StringGetAsync(key));
            Assert.True(await Redis.StringSetAsync(key, "updated", when: "xx"));
            Assert.Equal("updated", await Redis.StringGetAsync(key));
        }
        else
        {
            Assert.False(Redis.StringSet(key, "xx", when: "xx"));
            Assert.True(Redis.StringSet(key, "first", when: "nx"));
            Assert.False(Redis.StringSet(key, "second", when: "nx"));
            Assert.Equal("first", Redis.StringGet(key));
            Assert.True(Redis.StringSet(key, "updated", when: "xx"));
            Assert.Equal("updated", Redis.StringGet(key));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Missing_and_persistent_keys_have_no_ttl(bool useAsync)
    {
        var missing = NewKey();
        var persistent = NewKey();
        if (useAsync)
        {
            Assert.Equal(-1, await Redis.TTLAsync(missing));
            Assert.False(await Redis.KeyExpireAsync(missing, 10));
            Assert.True(await Redis.StringSetAsync(persistent, "value"));
            Assert.Equal(-1, await Redis.TTLAsync(persistent));
        }
        else
        {
            Assert.Equal(-1, Redis.TTL(missing));
            Assert.False(Redis.KeyExpire(missing, 10));
            Assert.True(Redis.StringSet(persistent, "value"));
            Assert.Equal(-1, Redis.TTL(persistent));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Setting_zero_expiry_removes_an_existing_key(bool useAsync)
    {
        var key = NewKey();
        Assert.True(await Redis.StringSetAsync(key, "value"));
        var changed = useAsync ? await Redis.KeyExpireAsync(key, 0) : Redis.KeyExpire(key, 0);
        Assert.True(changed);
        Assert.False(await Redis.KeyExistsAsync(key));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Set_with_expiry_and_subsequent_overwrite_follow_redis_ttl_rules(bool useAsync)
    {
        var key = NewKey();
        var set = useAsync
            ? await Redis.StringSetAsync(key, "first", TimeSpan.FromMinutes(1))
            : Redis.StringSet(key, "first", TimeSpan.FromMinutes(1));
        Assert.True(set);
        Assert.InRange(await Redis.TTLAsync(key), 0, 60);
        Assert.True(await Redis.StringSetAsync(key, "second"));
        Assert.Equal(-1, await Redis.TTLAsync(key));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Hash_delete_without_fields_removes_the_key(bool useAsync)
    {
        var key = NewKey();
        await Redis.HSetAsync(key, "field", "value");
        var deleted = useAsync ? await Redis.HDelAsync(key) : Redis.HDel(key);
        Assert.Equal(1, deleted);
        Assert.False(await Redis.KeyExistsAsync(key));
        Assert.Equal(0, useAsync ? await Redis.HDelAsync(key) : Redis.HDel(key));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Hash_missing_fields_and_partial_deletion_are_handled(bool useAsync)
    {
        var key = NewKey();
        await Redis.HMSetAsync(key, new Dictionary<string, string> { ["present"] = "value", ["keep"] = "other" });
        var values = useAsync ? await Redis.HMGetAsync(key, ["present", "missing"]) : Redis.HMGet(key, ["present", "missing"]);
        Assert.Equal("value", values["present"]);
        Assert.Null(values["missing"]);
        var deleted = useAsync ? await Redis.HDelAsync(key, ["present", "missing"]) : Redis.HDel(key, ["present", "missing"]);
        Assert.Equal(1, deleted);
        Assert.Equal("other", await Redis.HGetAsync(key, "keep"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Missing_string_and_hash_values_are_null(bool useAsync)
    {
        var key = NewKey();
        if (useAsync)
        {
            Assert.Null(await Redis.StringGetAsync(key));
            Assert.Null(await Redis.HGetAsync(key, "missing"));
        }
        else
        {
            Assert.Null(Redis.StringGet(key));
            Assert.Null(Redis.HGet(key, "missing"));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Hash_set_without_expiration_creates_a_persistent_hash(bool useAsync)
    {
        var key = NewKey();
        var values = new Dictionary<string, string> { ["field"] = "value" };
        var written = useAsync ? await Redis.HMSetAsync(key, values) : Redis.HMSet(key, values);
        Assert.True(written);
        Assert.Equal("value", await Redis.HGetAsync(key, "field"));
        Assert.Equal(-1, await Redis.TTLAsync(key));
    }
}
