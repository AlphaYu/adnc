using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Adnc.Shared.Application.Registrar;

public abstract partial class AbstractApplicationDependencyRegistrar
{
    /// <summary>
    /// Registers the EF Core context and repositories.
    /// </summary>
    protected virtual void AddEfCoreModule()
    {
        var connString = Configuration[NodeConsts.Mysql_ConnectionString] ?? throw new InvalidOperationException($"Configuration value '{NodeConsts.Mysql_ConnectionString}' is not set.");

        AddOperater();

        var moduleName = GetModuleName();
        var dbAction = GetDbBuilderAction();
        var mysqlAction = GetMysqlBuilderAction();
        Services.AddEfCoreMySqlModule(moduleName, connString, RepositoryOrDomainLayerAssembly, dbAction, mysqlAction, Lifetime);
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

    protected virtual Action<DbContextOptionsBuilder> GetDbBuilderAction()
    {
        return new Action<DbContextOptionsBuilder>(dbBuilder =>
        {
            dbBuilder.UseLowerCaseNamingConvention();
        });
    }

    protected virtual Action<MySqlDbContextOptionsBuilder> GetMysqlBuilderAction()
    {
        var migratorProject = GetMigratorProject();
        var migratorHistoryTable = GetMigratorHistoryTable();
        return new Action<MySqlDbContextOptionsBuilder>(mySqlbuilder =>
        {
            mySqlbuilder
                    .MinBatchSize(4)
                    .MigrationsAssembly(migratorProject)
                    .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
                    .MigrationsHistoryTable(migratorHistoryTable);
        });
    }

    protected virtual Action<SqlServerDbContextOptionsBuilder> GetSqlServerBuilderAction()
    {
        var migratorProject = GetMigratorProject();
        var migratorHistoryTable = GetMigratorHistoryTable();
        return new Action<SqlServerDbContextOptionsBuilder>(sqlServerbuilder =>
        {
            sqlServerbuilder
                    .MinBatchSize(4)
                    .MigrationsAssembly(migratorProject)
                    .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
                    .MigrationsHistoryTable(migratorHistoryTable);
        });
    }

    /// <summary>
    /// Gets the name of the migrations project.
    /// </summary>
    /// <returns></returns>
    protected virtual string GetMigratorProject() => RepositoryOrDomainLayerAssembly.GetName().Name ?? string.Empty;

    /// <summary>
    /// Gets the migrations historytable.
    /// </summary>
    /// <returns></returns>
    /// <exception cref="ArgumentException"></exception>
    protected virtual string GetMigratorHistoryTable()
    {
        var repositoryOrDomainAssemblyName = RepositoryOrDomainLayerAssembly.GetName().Name ?? string.Empty;
        var parts = repositoryOrDomainAssemblyName.Split('.');
        var suffix = parts.Length >= 2 ? parts[^2].ToLower() : throw new ArgumentException($"{nameof(RepositoryOrDomainLayerAssembly)} is invalid: {repositoryOrDomainAssemblyName}");
        return $"__ef_history_{suffix}";
    }

    /// <summary>
    /// Gets the module name based on the repository or domain layer assembly name.
    /// </summary>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException"></exception>
    protected string GetModuleName()
    {
        return RepositoryOrDomainLayerAssembly.GetName().Name ?? throw new InvalidOperationException("Assembly name cannot be null.");
    }
}
