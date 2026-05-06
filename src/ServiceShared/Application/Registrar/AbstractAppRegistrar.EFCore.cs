using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Adnc.Shared.Application.Registrar;

public abstract partial class AbstractAppRegistrar
{
    /// <summary>
    /// Registers the EF Core context and repositories.
    /// </summary>
    protected virtual void AddEFCoreModule()
    {
        var connString = Configuration[NodeConsts.Mysql_ConnectionString] ?? throw new InvalidOperationException($"Configuration value '{NodeConsts.Mysql_ConnectionString}' is not set.");

        AddOperater();

        var dbAction = GetDbBuilderAction();
        var migratorProject = GetMigratorProject();
        var mysqlAction = GetMysqlBuilderAction(migratorProject);
        Services.AddEfCoreMySqlModule(connString, RepositoryOrDomainLayerAssembly, dbAction, mysqlAction, Lifetime);
    }

    protected void AddOperater()
    {
        Services.TryAdd(new ServiceDescriptor(typeof(Operater), provider =>
        {
            var userContext = provider.GetRequiredService<UserContext>();
            return new Operater
            {
                Id = userContext.Id == 0 ? 1000000000000 : userContext.Id,
                Account = userContext.Account.IsNullOrEmpty() ? "system" : userContext.Account,
                Name = userContext.Name.IsNullOrEmpty() ? "system" : userContext.Name
            };

        }, Lifetime));
    }

    protected Action<DbContextOptionsBuilder> GetDbBuilderAction()
    {
        return new Action<DbContextOptionsBuilder>(dbBuilder =>
        {
            dbBuilder.UseLowerCaseNamingConvention();
        });
    }

    protected Action<MySqlDbContextOptionsBuilder> GetMysqlBuilderAction(string migratorProject)
    {
        return new Action<MySqlDbContextOptionsBuilder>(mySqlbuilder =>
        {
            mySqlbuilder
                    .MinBatchSize(4)
                    .MigrationsAssembly(migratorProject)
                    .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
        });
    }

    protected Action<SqlServerDbContextOptionsBuilder> GetSqlServerBuilderAction()
    {
        var migratorProject = GetMigratorProject();
        return new Action<SqlServerDbContextOptionsBuilder>(sqlServerbuilder =>
        {
            sqlServerbuilder
                    .MinBatchSize(4)
                    .MigrationsAssembly(migratorProject)
                    .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
        });
    }

    /// <summary>
    /// Gets the name of the migrations project.
    /// </summary>
    /// <returns></returns>
    protected virtual string GetMigratorProject() => RepositoryOrDomainLayerAssembly.GetName().Name ?? string.Empty;
}
