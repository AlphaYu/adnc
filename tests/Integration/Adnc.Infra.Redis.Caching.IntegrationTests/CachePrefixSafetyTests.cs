using Adnc.Infra.Redis.Caching.Provider;
using System.Reflection;

namespace Adnc.Infra.Redis.Caching.IntegrationTests;

public sealed class CachePrefixSafetyTests
{
    [Theory]
    [InlineData("*")]
    [InlineData("**")]
    [InlineData("***")]
    public void Wildcard_only_prefix_is_rejected(string prefix)
    {
        var method = typeof(DefaultCachingProvider).GetMethod("HandlePrefix", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        var exception = Assert.Throws<TargetInvocationException>(() => method.Invoke(null, [prefix]));
        Assert.IsType<ArgumentException>(exception.InnerException);
    }

    [Theory]
    [InlineData("prefix", "prefix*")]
    [InlineData("*prefix", "prefix*")]
    [InlineData("***prefix", "prefix*")]
    [InlineData("prefix*", "prefix*")]
    public void Valid_prefix_normalization_is_unchanged(string prefix, string expected)
    {
        var method = typeof(DefaultCachingProvider).GetMethod("HandlePrefix", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        Assert.Equal(expected, method.Invoke(null, [prefix]));
    }
}
