using System.Reflection;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.Repositories;
using Adnc.Infra.Repository.EfCore.Transaction;
using Adnc.Infra.Repository.Interceptor.Castle;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddEntityInfo(this IServiceCollection services, Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(assembly, nameof(assembly));

        var serviceType = typeof(IEntityInfo);
        var implType = assembly.ExportedTypes.SingleOrDefault(m => serviceType.IsAssignableFrom(m) && m.IsNotAbstractClass(true) && m.IsClass);
        if (implType is not null)
        {
            services.TryAddEnumerable(ServiceDescriptor.Singleton(serviceType, implType));
        }
        else
        {
            services.TryAddEnumerable(ServiceDescriptor.Singleton(serviceType, typeof(NullEntityInfo)));
        }
        return services;
    }

    public static IServiceCollection AddUowInterceptor(this IServiceCollection services, ServiceLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(lifetime, nameof(lifetime));

        services.TryAdd(new ServiceDescriptor(typeof(UowInterceptor), typeof(UowInterceptor), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(UowAsyncInterceptor), typeof(UowAsyncInterceptor), lifetime));
        return services;
    }

    public static IServiceCollection AddEfRepository(this IServiceCollection services, Assembly assembly, ServiceLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(assembly, nameof(assembly));
        ArgumentNullException.ThrowIfNull(lifetime, nameof(lifetime));

        services.TryAdd(new ServiceDescriptor(typeof(IEfRepository<>), typeof(EfRepository<>), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(IEfBasicRepository<>), typeof(EfBasicRepository<>), lifetime));
        return services;
    }
}
