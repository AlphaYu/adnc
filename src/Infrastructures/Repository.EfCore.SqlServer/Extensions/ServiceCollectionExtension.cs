using System.Reflection;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.SqlServer.Transaction;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class EfCoreSqlServerModuleMarker;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddEfCoreSqlServerInfrastructure(this IServiceCollection services, string connString, Action<DbContextOptionsBuilder> dbAction, Action<SqlServerDbContextOptionsBuilder> sqlServerAction, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(connString);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(dbAction);
        ArgumentNullException.ThrowIfNull(sqlServerAction);

        if (!services.HasRegistrationMarker<EfCoreSqlServerModuleMarker>())
        {
            services.AddRegistrationMarker<EfCoreSqlServerModuleMarker>();
            services.AddUowInterceptor(lifetime);

            var contextOptionsLifetime = lifetime == ServiceLifetime.Singleton ? ServiceLifetime.Singleton : ServiceLifetime.Scoped;
            services.AddDbContext<AdncDbContext>((sp, builder) =>
            {
                dbAction.Invoke(builder);
                builder.UseSqlServer(connString, sqlServerAction);
            }, contextLifetime: lifetime, optionsLifetime: contextOptionsLifetime);
            services.Replace(new ServiceDescriptor(typeof(AdncDbContext), sp =>
            {
                var options = sp.GetRequiredService<DbContextOptions<AdncDbContext>>();
                var entityInfos = sp.GetServices<IEntityInfo>();
                var operater = sp.GetRequiredService<Operater>();
                return new AdncDbContext(options, entityInfos, operater, multipleEntityInfos: true);
            }, lifetime));
            services.TryAdd(new ServiceDescriptor(typeof(DbContext), sp => sp.GetRequiredService<AdncDbContext>(), lifetime));
            services.TryAdd(new ServiceDescriptor(typeof(IUnitOfWork), typeof(SqlServerUnitOfWork<AdncDbContext>), lifetime));
        }

        return services;
    }

    public static IServiceCollection AddEfCoreSqlServerModule(this IServiceCollection services, string connString, Assembly assembly, Action<DbContextOptionsBuilder> dbAction, Action<SqlServerDbContextOptionsBuilder> sqlServerAction, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(connString);
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(dbAction);
        ArgumentNullException.ThrowIfNull(sqlServerAction);

        services.AddEfCoreSqlServerInfrastructure(connString, dbAction, sqlServerAction, lifetime);
        services.AddEfRepository(assembly, lifetime);
        services.AddEntityInfo(assembly);
        return services;
    }
}
