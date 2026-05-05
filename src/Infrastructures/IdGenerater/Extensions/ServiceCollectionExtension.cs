using Adnc.Infra.IdGenerater.Yitter;

namespace Microsoft.Extensions.DependencyInjection;

file sealed class IdGeneratorModuleMarker;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddIdGeneratorModule(this IServiceCollection services, IConfigurationSection redisSection, string name, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(redisSection, nameof(redisSection));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(name, nameof(name));

        if (services.HasRegistrationMarker<IdGeneratorModuleMarker>())
        {
            return services;
        }

        services.AddRegistrationMarker<IdGeneratorModuleMarker>();

        //var workerNode = Activator.CreateInstance(typeof(WorkerNode), services) as WorkerNode;
        return services
            .AddRedisModule(redisSection, lifetime)
            .AddSingleton(provider => ActivatorUtilities.CreateInstance<WorkerNode>(provider, name))
            .AddHostedService<WorkerNodeHostedService>();
    }
}
