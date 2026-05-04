using System.Reflection;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.SqlServer.Transaction;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddEfCoreSqlServerModule(this IServiceCollection services, string moduleName, string connString, Assembly assembly, Action<DbContextOptionsBuilder> dbAction, Action<SqlServerDbContextOptionsBuilder> sqlServerAction, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(moduleName);
        ArgumentNullException.ThrowIfNullOrEmpty(connString);
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(dbAction);
        ArgumentNullException.ThrowIfNull(sqlServerAction);

        if (!services.HasRegistered(nameof(AddEfCoreSqlServerModule)))
        {
            services.TryAdd(new ServiceDescriptor(typeof(IUnitOfWork), typeof(SqlServerUnitOfWorkForwarder<AdncDbContext>), lifetime));
            services.AddUowInterceptor(lifetime);
        }

        services.AddEfRepository(moduleName, assembly, lifetime);
        services.AddEntityInfo(moduleName, assembly);

        var descriptor = ServiceDescriptor.DescribeKeyed(typeof(AdncDbContext), moduleName, (sp, key) =>
        {
            var entityInfo = sp.GetRequiredKeyedService<IEntityInfo>(key);
            var operater = sp.GetRequiredService<Operater>();

            var builder = new DbContextOptionsBuilder<AdncDbContext>();
            dbAction.Invoke(builder);
            builder.UseSqlServer(connString, sqlServerAction);

            return new AdncDbContext(builder.Options, entityInfo, operater);
        }, lifetime);

        services.TryAdd(descriptor);
        return services;
    }
}
