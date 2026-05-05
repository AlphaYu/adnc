using System.Reflection;
using Adnc.Infra.Repository.EfCore;
using Adnc.Infra.Repository.EfCore.MySql.Transaction;
using DotNetCore.CAP;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

file sealed class EfCoreMySqlModuleMarker;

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

        if (!services.HasRegistrationMarker<EfCoreMySqlModuleMarker>())
        {
            services.AddRegistrationMarker<EfCoreMySqlModuleMarker>();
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
        services.Add(ServiceDescriptor.DescribeKeyed(typeof(IUnitOfWork), moduleName, (sp, key) =>
        {
            var dbContext = sp.GetRequiredKeyedService<AdncDbContext>(key);
            var logger = sp.GetService<ILogger<MySqlUnitOfWork<AdncDbContext>>>();
            var publisher = sp.GetService<ICapPublisher>();
            return new MySqlUnitOfWork<AdncDbContext>(dbContext, logger, publisher);
        }, lifetime));
        return services;
    }
}
