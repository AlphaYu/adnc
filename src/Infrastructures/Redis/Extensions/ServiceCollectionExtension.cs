using Adnc.Infra.Redis;
using Adnc.Infra.Redis.Configurations;
using Adnc.Infra.Redis.Core;
using Adnc.Infra.Redis.Core.Serialization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StackExchangeProvider = Adnc.Infra.Redis.Providers.StackExchange;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class RedisModuleMarker;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddRedisModule(this IServiceCollection services, IConfigurationSection redisSection, ServiceLifetime serviceLifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(redisSection, nameof(redisSection));

        if (services.HasRegistrationMarker<RedisModuleMarker>())
        {
            return services;
        }

        services.AddRegistrationMarker<RedisModuleMarker>();

        var redisConfig = redisSection.Get<RedisOptions>() ?? throw new InvalidDataException("RedisOptions is null");
        services.Configure<RedisOptions>(redisSection);
        services.AddSingleton<ISerializer>(provider =>
        {
            var serializerType = typeof(ISerializer);
            var scanedAssembly = typeof(ISerializer).Assembly;
            var serializers = scanedAssembly.ExportedTypes.Where(type => type.IsAssignableTo(serializerType) && type.IsNotAbstractClass(true));
            var serializerName = string.IsNullOrWhiteSpace(redisConfig.SerializerName) ? ConstValue.Serializer.DefaultBinarySerializerName : redisConfig.SerializerName;
            var instanceType = serializers.Single(x => x.Name.Contains(serializerName, StringComparison.CurrentCultureIgnoreCase));
            return (ISerializer)ActivatorUtilities.CreateInstance(provider, instanceType);
        });

        switch (redisConfig.Provider)
        {
            case ConstValue.Provider.StackExchange:
                AddAdncStackExchange(services);
                break;

            case ConstValue.Provider.ServiceStack:
                break;

            case ConstValue.Provider.FreeRedis:
                break;

            case ConstValue.Provider.CSRedis:
                break;

            default:
                throw new NotSupportedException(nameof(redisConfig.Provider));
        }

        return services;
    }

    private static IServiceCollection AddAdncStackExchange(IServiceCollection services)
    {
        services.AddSingleton<StackExchangeProvider.DefaultDatabaseProvider>();
        services.AddSingleton<StackExchangeProvider.DefaultRedisProvider>();
        services.AddSingleton<IRedisProvider>(provider => provider.GetRequiredService<StackExchangeProvider.DefaultRedisProvider>());
        services.AddSingleton<IDistributedLocker>(provider => provider.GetRequiredService<StackExchangeProvider.DefaultRedisProvider>());
        return services;
    }
}
