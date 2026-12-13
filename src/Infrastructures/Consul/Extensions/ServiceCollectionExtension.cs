using Adnc.Infra.Consul.Configuration;
using Adnc.Infra.Consul.Discover.Handler;
using Adnc.Infra.Consul.Registrar;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class ConsulModuleMarker;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddConsulModule(this IServiceCollection services, Func<bool> conditionAction, IConfigurationSection consulSection, Action<ConsulClientConfiguration>? configOverride = null, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        if (conditionAction())
        {
            return services.AddConsulModule(consulSection, configOverride, lifetime);
        }
        return services;
    }

    public static IServiceCollection AddConsulModule(this IServiceCollection services, IConfigurationSection consulSection, Action<ConsulClientConfiguration>? configOverride = null, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(consulSection, nameof(consulSection));

        if (services.HasRegistrationMarker<ConsulModuleMarker>())
        {
            return services;
        }

        services.Configure<ConsulOptions>(consulSection);
        services.AddHostedService<ConsulConfigurationReloadHostedService>();
        services.TryAddSingleton<RegistrationProvider>();
        services.AddHostedService(sp => sp.GetRequiredService<RegistrationProvider>());
        services.AddSingleton(sp =>
        {
            var configOptions = sp.GetRequiredService<IOptions<ConsulOptions>>();
            return new ConsulClient(x =>
            {
                if (configOverride is null)
                {
                    x.Address = new Uri(configOptions.Value.ConsulUrl);
                    x.Token = configOptions.Value.Token;
                }
                else
                {
                    configOverride.Invoke(x);
                }
            });
        });
        services.TryAdd(new ServiceDescriptor(typeof(ConsulDiscoverDelegatingHandler), typeof(ConsulDiscoverDelegatingHandler), lifetime));

        return services;
    }
}
