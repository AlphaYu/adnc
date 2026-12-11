using Adnc.Infra.EventBus;
using Adnc.Infra.EventBus.Cap;
using Adnc.Infra.EventBus.Cap.Filters;
using DotNetCore.CAP;
using DotNetCore.CAP.Filter;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SkyApm.Diagnostics.CAP;
using SkyApm.Utilities.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class CapModuleMarker;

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
