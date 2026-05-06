using System.Reflection;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class EfCoreMySqlModuleMarker;
sealed file class EFCoreMySqlDbContextMarker;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddEfCoreMySqlModule(this IServiceCollection services, string connString, Assembly assembly, Action<DbContextOptionsBuilder> dbAction, Action<MySqlDbContextOptionsBuilder> mysqlAction, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(connString);
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(dbAction);
        ArgumentNullException.ThrowIfNull(mysqlAction);

        if (services.HasRegistrationMarker<EfCoreMySqlModuleMarker>())
        {
            return services;
        }

        services.TryAdd(new ServiceDescriptor(typeof(IUnitOfWork), typeof(MySqlUnitOfWork<AdncDbContext>), lifetime));
        services.AddUowInterceptor(lifetime);
        services.AddEfRepository(assembly, lifetime);
        services.AddEntityInfo(assembly);

        var contextOptionsLifetime = lifetime == ServiceLifetime.Singleton ? ServiceLifetime.Singleton : ServiceLifetime.Scoped;
        var lazyVersion = new Lazy<ServerVersion>(() => ServerVersion.AutoDetect(connString));
        return services.AddDbContext<DbContext, AdncDbContext>((sp, builder) =>
        {
            dbAction.Invoke(builder);
            builder.UseMySql(connString, lazyVersion.Value, mysqlAction);
        }, contextLifetime: lifetime, optionsLifetime: contextOptionsLifetime);
    }

    public static IServiceCollection AddEFCoreMySqlDbContext(this IServiceCollection services, string connString, Action<DbContextOptionsBuilder> dbAction, Action<MySqlDbContextOptionsBuilder> mysqlAction, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(connString);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(dbAction);
        ArgumentNullException.ThrowIfNull(mysqlAction);

        if (services.HasRegistrationMarker<EFCoreMySqlDbContextMarker>())
        {
            return services;
        }

        services.TryAdd(new ServiceDescriptor(typeof(IUnitOfWork), typeof(MySqlUnitOfWork<AdncDbContext>), lifetime));
        services.AddUowInterceptor(lifetime);

        var contextOptionsLifetime = lifetime == ServiceLifetime.Singleton ? ServiceLifetime.Singleton : ServiceLifetime.Scoped;
        var lazyVersion = new Lazy<ServerVersion>(() => ServerVersion.AutoDetect(connString));
        services.AddDbContext<AdncDbContext>((sp, builder) =>
        {
            dbAction(builder);
            builder.UseMySql(connString, lazyVersion.Value, mysqlAction);
        }, contextLifetime: lifetime, optionsLifetime: contextOptionsLifetime);

        // 使用显式工厂替换类型注册，避免双构造函数歧义
        services.Replace(new ServiceDescriptor(typeof(AdncDbContext), sp =>
        {
            var options = sp.GetRequiredService<DbContextOptions<AdncDbContext>>();
            var entityInfos = sp.GetServices<IEntityInfo>();
            var operater = sp.GetRequiredService<Operater>();
            return new AdncDbContext(options, entityInfos, operater);
        }, lifetime));

        services.TryAdd(new ServiceDescriptor(
            typeof(DbContext),
            sp => sp.GetRequiredService<AdncDbContext>(),
            lifetime));

        return services;
    }

}
