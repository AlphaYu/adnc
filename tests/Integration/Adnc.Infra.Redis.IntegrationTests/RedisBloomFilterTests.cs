namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class RedisBloomFilterTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    [RedisBloomFact]
    public async Task Bloom_filter_supports_single_and_batch_add_and_lookup()
    {
        var key = NewKey();
        await Redis.BfReserveAsync(key, 0.001, 100);
        Assert.False(await Redis.BfExistsAsync(key, "first"));
        Assert.True(await Redis.BfAddAsync(key, "first"));
        Assert.False(await Redis.BfAddAsync(key, "first"));
        var added = await Redis.BfAddAsync(key, new[] { "second", "third" });
        Assert.Equal([true, true], added);
        Assert.True(await Redis.BfExistsAsync(key, "first"));
        var found = await Redis.BfExistsAsync(key, new[] { "first", "second", "third" });
        Assert.Equal([true, true, true], found);
    }
}

public sealed class RedisBloomFactAttribute : FactAttribute
{
    public RedisBloomFactAttribute()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("ADNC_TEST_REDIS_BLOOM"), "true", StringComparison.OrdinalIgnoreCase))
        {
            Skip = "Requires RedisBloom; set ADNC_TEST_REDIS_BLOOM=true to run.";
        }
    }
}
