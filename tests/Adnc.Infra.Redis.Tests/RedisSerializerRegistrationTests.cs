using Adnc.Infra.Redis.Core.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Redis.Tests;

public sealed class RedisSerializerRegistrationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Missing_serializer_defaults_to_json(string? serializerName)
    {
        using var provider = CreateProvider(serializerName);
        var serializer = provider.GetRequiredService<ISerializer>();

        var serialized = serializer.Serialize("value");
        Assert.Equal("value", serializer.Deserialize<string>(serialized));
        Assert.IsType<DefaultJsonSerializer>(serializer);
    }

    [Theory]
    [InlineData("json", typeof(DefaultJsonSerializer))]
    [InlineData("proto", typeof(DefaultProtobufSerializer))]
    public void Explicit_supported_serializer_is_selected(string serializerName, Type expectedType)
    {
        using var provider = CreateProvider(serializerName);

        Assert.IsType(expectedType, provider.GetRequiredService<ISerializer>());
    }

    [Fact]
    public void Binary_serializer_is_not_available()
    {
        using var provider = CreateProvider("binary");

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<ISerializer>());
    }

    private static ServiceProvider CreateProvider(string? serializerName)
    {
        var values = new Dictionary<string, string?>
        {
            ["Redis:Provider"] = "StackExchange",
            ["Redis:SerializerName"] = serializerName
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return new ServiceCollection()
            .AddRedisModule(configuration.GetSection("Redis"))
            .BuildServiceProvider();
    }
}
