using Adnc.Infra.IdGenerater.Yitter;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class IdGeneratorModuleMarker;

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
        services.AddRedisModule(redisSection, lifetime);
        services.TryAddSingleton(provider => ActivatorUtilities.CreateInstance<WorkerNode>(provider, name));
        services.AddHostedService<WorkerNodeHostedService>();
        return services;
    }
}
