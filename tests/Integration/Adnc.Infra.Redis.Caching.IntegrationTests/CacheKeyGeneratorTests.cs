using System.Reflection;
using Adnc.Shared.Application.Interceptors;

namespace Adnc.Infra.Redis.Caching.IntegrationTests;

public sealed class CacheKeyGeneratorTests
{
    [Fact]
    public void Null_arguments_and_null_string_representations_can_generate_keys()
    {
        var generator = new DefaultCachingKeyGenerator();
        var method = typeof(CacheKeyGeneratorTests).GetMethod(nameof(Null_arguments_and_null_string_representations_can_generate_keys))!;

        Assert.Equal("prefix:0", generator.GetCacheKey(method, null, "prefix"));
        Assert.Equal(["prefix:empty:null"], generator.GetCacheKeys(method, [null], "prefix"));
        Assert.Equal("prefix:", generator.GetCacheKey(method, [new NullStringValue()], "prefix"));
    }

    [Theory]
    [InlineData(null, "prefix:empty:null")]
    [InlineData("", "prefix:empty:empty")]
    [InlineData("alice", "prefix:alice")]
    public void Null_and_empty_parameters_use_distinct_keys(string? value, string expected)
    {
        var generator = new DefaultCachingKeyGenerator();
        var method = typeof(CacheKeyGeneratorTests).GetMethod(nameof(Null_and_empty_parameters_use_distinct_keys))!;

        Assert.Equal(expected, generator.GetCacheKey(method, [value], "prefix"));
        Assert.Equal([expected], generator.GetCacheKeys(method, [value], "prefix"));
    }

    private sealed class NullStringValue
    {
        public override string? ToString() => null;
    }

    [Fact]
    public void Key_generation_uses_selected_parameters_and_expands_array_arguments()
    {
        var generator = new DefaultCachingKeyGenerator();
        var selected = typeof(CacheKeyGeneratorTests).GetMethod(nameof(SelectedParameters), BindingFlags.Static | BindingFlags.NonPublic)!;
        var array = typeof(CacheKeyGeneratorTests).GetMethod(nameof(ArrayParameter), BindingFlags.Static | BindingFlags.NonPublic)!;

        Assert.Equal("prefix:7", generator.GetCacheKey(selected, [3, 7], "prefix"));
        Assert.Equal(["prefix:1", "prefix:2"], generator.GetCacheKeys(array, [new[] { 1, 2 }], "prefix"));
    }

    [Fact]
    public void Selected_parameter_is_kept_when_an_earlier_argument_has_the_same_value()
    {
        var method = typeof(CacheKeyGeneratorTests).GetMethod(nameof(SelectedParameters), BindingFlags.Static | BindingFlags.NonPublic)!;
        var generator = new DefaultCachingKeyGenerator();

        Assert.Equal("prefix:7", generator.GetCacheKey(method, [7, 7], "prefix"));
    }

    private static void SelectedParameters(int ignored, [CachingParam] int id) { }

    private static void ArrayParameter(int[] values) { }
}
