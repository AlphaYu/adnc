using Generator = Adnc.Infra.IdGenerater.Yitter.IdGenerater;

namespace Adnc.Infra.IdGenerater.UnitTests;

public sealed class IdGeneraterTests
{
    static IdGeneraterTests()
    {
        Generator.SetWorkerId(1);
    }

    [Fact]
    public void Generates_unique_ids_within_a_batch()
    {
        var ids = Generator.GetNextIds(1000);

        Assert.Equal(1000, ids.Distinct().Count());
        Assert.All(ids, id => Assert.True(id > 0));
    }

    [Fact]
    public void Formats_prefixed_ids_using_trimmed_uppercase_prefix()
    {
        var id = Generator.GetNextIdString("  order- ");

        Assert.StartsWith("ORDER-", id, StringComparison.Ordinal);
        Assert.True(long.TryParse(id["ORDER-".Length..], out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100001)]
    public void Rejects_invalid_batch_sizes(int number)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Generator.GetNextIds(number));
    }
}
