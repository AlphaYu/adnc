using System.Reflection;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.SqlServer.Transaction;
using Adnc.Infra.Repository.EfCore.Transaction;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class EfCoreSqlServerModuleMarker;
sealed file class ModulithEFCoreSqlServerDbContextMarker;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddEfCoreSqlServerModule(this IServiceCollection services, string connString, Assembly assembly, Action<DbContextOptionsBuilder> dbAction, Action<SqlServerDbContextOptionsBuilder> sqlServerAction, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(connString);
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(dbAction);
        ArgumentNullException.ThrowIfNull(sqlServerAction);

        if (services.HasRegistrationMarker<EfCoreSqlServerModuleMarker>())
        {
            return services;
        }

        services.AddSqlServerUnitOfWork(lifetime);
        services.AddUowInterceptor(lifetime);
        services.AddEfRepository(lifetime);
        services.AddEntityInfo(assembly);

        var contextOptionsLifetime = lifetime == ServiceLifetime.Singleton ? ServiceLifetime.Singleton : ServiceLifetime.Scoped;
        services.TryAdd(new ServiceDescriptor(typeof(AdncDbContext), sp =>
            new AdncDbContext(sp.GetRequiredService<DbContextOptions<AdncDbContext>>(),
                sp.GetRequiredService<IEntityInfo>(), sp.GetRequiredService<Operater>()), lifetime));
        return services.AddDbContext<AdncDbContext>((sp, builder) =>
        {
            dbAction.Invoke(builder);
            builder.UseSqlServer(connString, sqlServerAction);
        }, contextLifetime: lifetime, optionsLifetime: contextOptionsLifetime);
    }

    public static IServiceCollection AddModulithEFCoreSqlServerDbContext(this IServiceCollection services, string connString, string migratorProject, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNullOrEmpty(connString);
        ArgumentNullException.ThrowIfNullOrEmpty(migratorProject);

        if (services.HasRegistrationMarker<ModulithEFCoreSqlServerDbContextMarker>())
        {
            return services;
        }

        services.AddSqlServerUnitOfWork(lifetime);
        services.AddUowInterceptor(lifetime);

        var dbAction = new Action<DbContextOptionsBuilder>(dbBuilder => dbBuilder.UseLowerCaseNamingConvention());
        var sqlServerAction = new Action<SqlServerDbContextOptionsBuilder>(sqlServerBuilder =>
        {
            sqlServerBuilder
                    .MinBatchSize(4)
                    .MigrationsAssembly(migratorProject)
                    .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
        });
        var contextOptionsLifetime = lifetime == ServiceLifetime.Singleton ? ServiceLifetime.Singleton : ServiceLifetime.Scoped;
        services.AddDbContext<AdncDbContext>((sp, builder) =>
        {
            dbAction(builder);
            builder.UseSqlServer(connString, sqlServerAction);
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

    private static void AddSqlServerUnitOfWork(this IServiceCollection services, ServiceLifetime lifetime)
    {
        services.TryAdd(new ServiceDescriptor(typeof(IEventTransactionFactory<SqlServerUnitOfWork>), typeof(SqlServerCapEventTransactionFactory), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(IUnitOfWork), typeof(SqlServerUnitOfWork), lifetime));
    }
}
