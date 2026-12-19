using Adnc.Infra.Redis.Core.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Redis.IntegrationTests;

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

    [Fact]
    public void Json_serializer_preserves_null_values()
    {
        ISerializer serializer = new DefaultJsonSerializer();
        var encoded = serializer.Serialize<string?>(null);
        Assert.Null(serializer.Deserialize<string>(encoded));
        Assert.Null(serializer.Deserialize(encoded, typeof(string)));
    }

    [Fact]
    public void Protobuf_object_deserialization_rejects_an_unbacked_segment()
    {
        ISerializer serializer = new DefaultProtobufSerializer();
        Assert.Throws<EndOfStreamException>(() => serializer.DeserializeObject(default));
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
