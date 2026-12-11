using System.Reflection;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using Adnc.Infra.Repository.EfCore.Transaction;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class EfCoreMySqlModuleMarker;
sealed file class ModulithEFCoreMySqlDbContextMarker;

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

        services.AddMySqlUnitOfWork(lifetime);
        services.AddUowInterceptor(lifetime);
        services.AddEfRepository(lifetime);
        services.AddEntityInfo(assembly);

        var contextOptionsLifetime = lifetime == ServiceLifetime.Singleton ? ServiceLifetime.Singleton : ServiceLifetime.Scoped;
        var lazyVersion = new Lazy<ServerVersion>(() => ServerVersion.AutoDetect(connString));
        services.TryAdd(new ServiceDescriptor(typeof(AdncDbContext), sp =>
            new AdncDbContext(sp.GetRequiredService<DbContextOptions<AdncDbContext>>(),
                sp.GetRequiredService<IEntityInfo>(), sp.GetRequiredService<Operater>()), lifetime));
        return services.AddDbContext<AdncDbContext>((sp, builder) =>
        {
            dbAction.Invoke(builder);
            builder.UseMySql(connString, lazyVersion.Value, mysqlAction);
        }, contextLifetime: lifetime, optionsLifetime: contextOptionsLifetime);
    }

    public static IServiceCollection AddModulithEFCoreMySqlDbContext(this IServiceCollection services, string connString, string migratorProject, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNullOrEmpty(connString);
        ArgumentNullException.ThrowIfNullOrEmpty(migratorProject);

        if (services.HasRegistrationMarker<ModulithEFCoreMySqlDbContextMarker>())
        {
            return services;
        }

        services.AddMySqlUnitOfWork(lifetime);
        services.AddUowInterceptor(lifetime);

        var dbAction = new Action<DbContextOptionsBuilder>(dbBuilder => dbBuilder.UseLowerCaseNamingConvention());
        var mysqlAction = new Action<MySqlDbContextOptionsBuilder>(mySqlbuilder =>
        {
            mySqlbuilder
                    .MinBatchSize(4)
                    .MigrationsAssembly(migratorProject)
                    .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
        });
        var contextOptionsLifetime = lifetime == ServiceLifetime.Singleton ? ServiceLifetime.Singleton : ServiceLifetime.Scoped;
        var lazyVersion = new Lazy<ServerVersion>(() => ServerVersion.AutoDetect(connString));
        services.AddDbContext<AdncDbContext>((sp, builder) =>
        {
            dbAction(builder);
            builder.UseMySql(connString, lazyVersion.Value, mysqlAction);
        }, contextLifetime: lifetime, optionsLifetime: contextOptionsLifetime);

        services.Replace(new ServiceDescriptor(typeof(AdncDbContext), sp =>
        {
            var options = sp.GetRequiredService<DbContextOptions<AdncDbContext>>();
            var entityInfos = sp.GetServices<IEntityInfo>();
            var operater = sp.GetRequiredService<Operater>();
            return new AdncDbContext(options, entityInfos, operater);
        }, lifetime));

        return services;
    }

    private static void AddMySqlUnitOfWork(this IServiceCollection services, ServiceLifetime lifetime)
    {
        services.TryAdd(new ServiceDescriptor(typeof(IEventTransactionFactory<MySqlUnitOfWork>), typeof(MySqlCapEventTransactionFactory), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(IUnitOfWork), typeof(MySqlUnitOfWork), lifetime));
    }
}
