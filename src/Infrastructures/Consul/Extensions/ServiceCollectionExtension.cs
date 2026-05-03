using Adnc.Infra.Consul.Configuration;
using Adnc.Infra.Consul.Discover.Handler;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddConsulModule(this IServiceCollection services, Func<bool> conditionAction, IConfigurationSection consulSection, Action<ConsulClientConfiguration>? configOverride = null, ServiceLifetime serviceLifetime = ServiceLifetime.Scoped)
    {
        if (conditionAction())
        {
            return services.AddConsulModule(consulSection, configOverride, serviceLifetime);
        }
        return services;
    }

    public static IServiceCollection AddConsulModule(this IServiceCollection services, IConfigurationSection consulSection, Action<ConsulClientConfiguration>? configOverride = null, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(consulSection, nameof(consulSection));

        if (services.HasRegistered(nameof(AddConsulModule)))
        {
            return services;
        }

        services
           .Configure<ConsulOptions>(consulSection)
           .AddSingleton(provider =>
           {
               var configOptions = provider.GetRequiredService<IOptions<ConsulOptions>>();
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
           })
           .TryAdd(new ServiceDescriptor(typeof(ConsulDiscoverDelegatingHandler), typeof(ConsulDiscoverDelegatingHandler), lifetime));

        return services;
    }
}
