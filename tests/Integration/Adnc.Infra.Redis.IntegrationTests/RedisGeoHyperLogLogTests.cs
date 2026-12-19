namespace Adnc.Infra.Redis.IntegrationTests;

public sealed class RedisGeoHyperLogLogTests(RedisFixture fixture) : RedisTestBase(fixture), IClassFixture<RedisFixture>
{
    [Fact]
    public async Task HyperLogLog_counts_and_merges_values()
    {
        var first = NewKey();
        var second = NewKey();
        var merged = NewKey();
        Assert.True(Redis.PfAdd(first, new List<string> { "a", "b" }));
        Assert.True(await Redis.PfAddAsync(second, new List<string> { "b", "c" }));
        Assert.Equal(2, Redis.PfCount([first]));
        Assert.Equal(3, await Redis.PfCountAsync([first, second]));
        Assert.True(Redis.PfMerge(merged, [first, second]));
        Assert.Equal(3, Redis.PfCount([merged]));
        var another = NewKey();
        Assert.True(await Redis.PfMergeAsync(another, [first, second]));
        Assert.Equal(3, await Redis.PfCountAsync([another]));
    }

    [Fact]
    public async Task Geo_operations_return_positions_hashes_and_distances()
    {
        var key = NewKey();
        Assert.Equal(1, Redis.GeoAdd(key, [(13.361389, 38.115556, "Palermo")]));
        Assert.Equal(1, await Redis.GeoAddAsync(key, [(15.087269, 37.502669, "Catania")]));
        Assert.InRange(Redis.GeoDist(key, "Palermo", "Catania", "km")!.Value, 160, 180);
        Assert.InRange((await Redis.GeoDistAsync(key, "Palermo", "Catania", "km"))!.Value, 160, 180);
        Assert.Null(Redis.GeoDist(key, "Palermo", "missing"));
        var hashes = Redis.GeoHash(key, ["Palermo", "Catania"]);
        var hashesAsync = await Redis.GeoHashAsync(key, ["Palermo", "Catania"]);
        Assert.Equal(2, hashes.Count);
        Assert.Equal(hashes, hashesAsync);
        var positions = Redis.GeoPos(key, ["Palermo", "missing"]);
        var positionsAsync = await Redis.GeoPosAsync(key, ["Palermo", "missing"]);
        Assert.InRange(positions[0]!.Value.longitude, 13.36, 13.37);
        Assert.InRange(positions[0]!.Value.latitude, 38.11, 38.12);
        Assert.Null(positions[1]);
        Assert.Equal(positions, positionsAsync);
    }

    [Theory]
    [InlineData("m", 160000, 180000)]
    [InlineData("km", 160, 180)]
    [InlineData("mi", 99, 112)]
    [InlineData("ft", 520000, 590000)]
    public async Task Geo_distance_supports_each_unit(string unit, double minimum, double maximum)
    {
        var key = NewKey();
        await Redis.GeoAddAsync(key, [(13.361389, 38.115556, "Palermo"), (15.087269, 37.502669, "Catania")]);
        Assert.InRange(Redis.GeoDist(key, "Palermo", "Catania", unit)!.Value, minimum, maximum);
        Assert.InRange((await Redis.GeoDistAsync(key, "Palermo", "Catania", unit))!.Value, minimum, maximum);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Geo_hash_preserves_missing_members(bool useAsync)
    {
        var key = NewKey();
        await Redis.GeoAddAsync(key, [(13.361389, 38.115556, "Palermo")]);
        var hashes = useAsync ? await Redis.GeoHashAsync(key, ["Palermo", "missing"]) : Redis.GeoHash(key, ["Palermo", "missing"]);
        Assert.NotNull(hashes[0]);
        Assert.Null(hashes[1]);
    }
}
