using Adnc.Shared;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Adnc.Infra.Repository.EfCore;

public static class ModulithEFCoreDbContextExtension
{
    public static IServiceCollection AddModulithEFCoreDbContext(
        this IServiceCollection services
        , IServiceInfo serviceInfo
        , IConfiguration configuration
        , string migratorProject = ""
        , ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(serviceInfo);
        ArgumentNullException.ThrowIfNull(configuration);

        if (migratorProject.IsNullOrWhiteSpace())
        {
            var hostAssemblyName = serviceInfo.StartAssembly.GetName().Name ?? string.Empty;
            if (hostAssemblyName.IsNullOrEmpty() || !hostAssemblyName.EndsWith(".Host", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"The host assembly name '{hostAssemblyName}' is invalid. It should end with '.Host' to determine the corresponding migrations assembly.");
            }
            migratorProject = hostAssemblyName.Replace(".Host", ".Migrations", StringComparison.OrdinalIgnoreCase);
        }

        var connString = configuration[NodeConsts.Mysql_ConnectionString] ?? throw new InvalidOperationException($"Configuration value '{NodeConsts.Mysql_ConnectionString}' is not set.");
        var lazyVersion = new Lazy<ServerVersion>(() => ServerVersion.AutoDetect(connString));

        var dbAction = new Action<DbContextOptionsBuilder>(dbBuilder => dbBuilder.UseLowerCaseNamingConvention());
        var mysqlAction = new Action<MySqlDbContextOptionsBuilder>(mySqlbuilder =>
        {
            mySqlbuilder
                    .MinBatchSize(4)
                    .MigrationsAssembly(migratorProject)
                    .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
        });

        return services.AddEFCoreMySqlDbContext(connString, dbAction, mysqlAction, lifetime);
    }
}
