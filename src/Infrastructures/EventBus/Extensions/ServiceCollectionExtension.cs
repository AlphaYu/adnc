using System.Reflection;
using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Cap;
using Adnc.Infra.EventBus.Cap.Filters;
using Adnc.Infra.EventBus.RabbitMq;
using DotNetCore.CAP;
using DotNetCore.CAP.Filter;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SkyApm.Diagnostics.CAP;
using SkyApm.Utilities.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class CapModuleMarker;
sealed file class RabbitMqModuleMarker;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddCapModule(this IServiceCollection services, IEnumerable<Type> capSubscribes, Action<CapOptions> setupAction, Action<IServiceCollection>? registrarAction = null, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(capSubscribes, nameof(capSubscribes));
        ArgumentNullException.ThrowIfNull(setupAction, nameof(setupAction));

        return AddCapModule<DefaultCapFilter>(services, capSubscribes, setupAction, registrarAction, lifetime);
    }

    public static IServiceCollection AddCapModule<TSubscribeFilter>(this IServiceCollection services, IEnumerable<Type> capSubscribes, Action<CapOptions> setupAction, Action<IServiceCollection>? registrarAction = null, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    where TSubscribeFilter : class, ISubscribeFilter
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(capSubscribes, nameof(capSubscribes));
        ArgumentNullException.ThrowIfNull(setupAction, nameof(setupAction));

        capSubscribes.ForEach(subScriber => services.TryAdd(new ServiceDescriptor(subScriber, subScriber, lifetime)));

        if (services.HasRegistrationMarker<CapModuleMarker>())
        {
            return services;
        }

        services.AddRegistrationMarker<CapModuleMarker>();
        registrarAction?.Invoke(services);

        if (IsEnableSkyApm())
        {
            services.AddSkyApmExtensions().AddCap();
        }

        services
            .AddSingleton<IEventPublisher, CapPublisher>()
            .AddCap(setupAction)
            .AddSubscribeFilter<TSubscribeFilter>();

        return services;
    }

    public static IServiceCollection AddRabbitMqModule(this IServiceCollection services, Assembly? assembly, IConfigurationSection rabitmqSection, string clientProvidedName, Action<IServiceCollection>? registrarAction = null)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(rabitmqSection, nameof(rabitmqSection));
        ArgumentNullException.ThrowIfNullOrWhiteSpace(clientProvidedName, nameof(clientProvidedName));

        if (services.HasRegistrationMarker<RabbitMqModuleMarker>())
        {
            return services;
        }

        services.AddRegistrationMarker<RabbitMqModuleMarker>();
        registrarAction?.Invoke(services);
        services.Configure<RabbitMQOptions>(rabitmqSection);

        if (assembly is not null)
        {
            var serviceType = typeof(BaseRabbitMqConsumer);
            var implTypes = assembly.ExportedTypes.Where(type => type.IsAssignableTo(serviceType) && type.IsNotAbstractClass(true));
            if (implTypes is not null && implTypes.Any())
            {
                var descriptors = implTypes.Select(implType => new ServiceDescriptor(typeof(IHostedService), implType, ServiceLifetime.Singleton));
                services.TryAddEnumerable(descriptors);
            }
        }

        return services
             .AddSingleton<IConnectionManager>(provider =>
             {
                 var options = provider.GetRequiredService<IOptions<RabbitMQOptions>>();
                 var logger = provider.GetRequiredService<ILogger<ConnectionManager>>();
                 var clientName = clientProvidedName.IsNullOrWhiteSpace() ? clientProvidedName : "unknow";
                 return ConnectionManager.GetInstance(options, clientName, logger);
             })
             .AddSingleton<RabbitMqProducer>();
    }

    private static bool IsEnableSkyApm()
    {
        var env = Environment.GetEnvironmentVariable("ASPNETCORE_HOSTINGSTARTUPASSEMBLIES");
        if (string.IsNullOrWhiteSpace(env))
        {
            return false;
        }
        else
        {
            return env.Contains("SkyAPM.Agent.AspNetCore");
        }
    }
}
