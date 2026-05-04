using System.Reflection;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddEfCoreMySqlModule(this IServiceCollection services, string moduleName, string connString, Assembly assembly, Action<DbContextOptionsBuilder> dbAction, Action<MySqlDbContextOptionsBuilder> mysqlAction, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNullOrEmpty(moduleName);
        ArgumentNullException.ThrowIfNullOrEmpty(connString);
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(dbAction);
        ArgumentNullException.ThrowIfNull(mysqlAction);

        if (!services.HasRegistered(nameof(AddEfCoreMySqlModule)))
        {
            services.TryAdd(new ServiceDescriptor(typeof(IUnitOfWork), typeof(MySqlUnitOfWorkForwarder<AdncDbContext>), lifetime));
            services.AddUowInterceptor(lifetime);
        }

        services.AddEfRepository(moduleName, assembly, lifetime);
        services.AddEntityInfo(moduleName, assembly);

        var lazyVersion = new Lazy<ServerVersion>(() => ServerVersion.AutoDetect(connString));
        var descriptor = ServiceDescriptor.DescribeKeyed(typeof(AdncDbContext), moduleName, (sp, key) =>
        {
            var entityInfo = sp.GetRequiredKeyedService<IEntityInfo>(key);
            var operater = sp.GetRequiredService<Operater>();

            var builder = new DbContextOptionsBuilder<AdncDbContext>();
            dbAction.Invoke(builder);
            builder.UseMySql(connString, lazyVersion.Value, mysqlAction);

            return new AdncDbContext(builder.Options, entityInfo, operater);
        }, lifetime);

        services.TryAdd(descriptor);
        return services;
    }
}
