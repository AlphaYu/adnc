using Adnc.Infra.Redis.Caching.Core.BloomFilter;

namespace Adnc.Infra.Redis.Caching.IntegrationTests;

public sealed class NullBloomFilterTests
{
    [Fact]
    public async Task Single_and_batch_existence_checks_allow_every_value()
    {
        var filter = new NullBloomFilter(
            new Lazy<IRedisProvider>(() => throw new InvalidOperationException()),
            new Lazy<IDistributedLocker>(() => throw new InvalidOperationException()));

        Assert.True(await filter.ExistsAsync("one"));
        var results = await filter.ExistsAsync(["one", "two"]);
        Assert.Equal([true, true], results);
        Assert.Empty(await filter.ExistsAsync(Array.Empty<string>()));
    }
}
