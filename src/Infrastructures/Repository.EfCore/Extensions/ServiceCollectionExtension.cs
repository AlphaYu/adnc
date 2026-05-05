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
    public static IServiceCollection AddEntityInfo(this IServiceCollection services, string moduleName, Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNullOrEmpty(moduleName, nameof(moduleName));
        ArgumentNullException.ThrowIfNull(assembly, nameof(assembly));

        var serviceType = typeof(IEntityInfo);
        var implType = assembly.ExportedTypes.SingleOrDefault(m => serviceType.IsAssignableFrom(m) && m.IsNotAbstractClass(true) && m.IsClass);
        if (implType is not null)
        {
            services.TryAddKeyedSingleton(serviceType, moduleName, implType);
        }
        else
        {
            services.TryAddKeyedSingleton(serviceType, moduleName, typeof(NullEntityInfo));
        }
        return services;
    }

    public static IServiceCollection AddUowInterceptor(this IServiceCollection services, ServiceLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(lifetime, nameof(lifetime));

        services.TryAdd(new ServiceDescriptor(typeof(IUnitOfWorkFactory), typeof(EfCoreUnitOfWorkFactory), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(IUnitOfWork), sp => sp.GetRequiredService<IUnitOfWorkFactory>().Create(), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(UowInterceptor), typeof(UowInterceptor), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(UowAsyncInterceptor), typeof(UowAsyncInterceptor), lifetime));
        return services;
    }

    public static IServiceCollection AddEfRepository(this IServiceCollection services, string moduleName, Assembly assembly, ServiceLifetime lifetime)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(assembly, nameof(assembly));
        ArgumentNullException.ThrowIfNullOrEmpty(moduleName, nameof(moduleName));
        ArgumentNullException.ThrowIfNull(lifetime, nameof(lifetime));

        var entityTypes = assembly.GetExportedTypes()
                       .Where(m => m.FullName != null && !m.IsAbstract && m.IsClass)
                       .Where(m => typeof(EfEntity).IsAssignableFrom(m) || (m.IsSubclassOf(typeof(Entity)) && typeof(IEntity<long>).IsAssignableFrom(m)))
                       .ToList();

        entityTypes.ForEach(t => EntityModuleMap.Add(t, moduleName));

        //services.TryAdd(new ServiceDescriptor(typeof(IEfRepository<>), typeof(EfRepository<>), lifetime));
        //services.TryAdd(new ServiceDescriptor(typeof(IEfBasicRepository<>), typeof(EfBasicRepository<>), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(IEfRepository<>), typeof(EfRepositoryForwarder<>), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(IEfBasicRepository<>), typeof(EfBasicRepositoryForwarder<>), lifetime));
        return services;
    }
}
