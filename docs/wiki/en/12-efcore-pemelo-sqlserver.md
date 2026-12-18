# ADNC Repositories: Switching the EF Core Provider

[GitHub repository](https://github.com/alphayu/adnc)

The repository currently provides EF Core provider registrations for MySQL and SQL Server in `Adnc.Infra.Repository.EfCore.Mysql` and `Adnc.Infra.Repository.EfCore.SqlServer`. Dapper's supported database list does not imply that an EF Core provider is implemented. A provider switch also requires the matching EF provider, migrations project, and CAP storage configuration.

## Default configuration

`AbstractAppRegistrar.AddEFCoreModule()` currently reads `Mysql:ConnectionString` and calls `AddEfCoreMySqlModule`. It registers the model configuration contributor from `RepositoryLayerAssembly` and uses the Repository assembly name as the default migrations assembly.

## Switching to SQL Server

Override `AddEFCoreModule` in the application registrar and use the SQL Server connection string and `AddEfCoreSqlServerModule`:

```csharp
protected override void AddEFCoreModule()
{
    var connectionString = Configuration[NodeConsts.SqlServer_ConnectionString]
        ?? throw new InvalidOperationException("SqlServer:ConnectionString is not configured.");

    AddOperater();
    Services.AddEfCoreSqlServerModule(
        connectionString,
        RepositoryLayerAssembly,
        GetDbBuilderAction(),
        GetSqlServerBuilderAction(),
        Lifetime);
}
```

Reference `Adnc.Infra.Repository.EfCore.SqlServer` from the application project and use the same provider in the migrations project. Add the matching SQL Server health-check provider if needed. Store connection strings in secret management or environment configuration; do not commit real credentials.

If CAP is used, its storage provider must match the database provider. The base `AddCapEventBus` selects both the connection string and CAP provider from `DbTypes`: `MYSQL` uses `Mysql:ConnectionString`, and `SQLSERVER` uses `SqlServer:ConnectionString`. Other database types are not currently supported for CAP storage and cause a `NotSupportedException`.

## Choosing providers per service

Each independent service can reference and register its own provider package, so different services can use different databases. A modulith that shares one `AdncDbContext` must select one provider for that context; do not configure MySQL and SQL Server simultaneously on it.

A provider change is more than replacing a connection string: check provider references, migrations assembly, CAP storage, health checks, naming conventions, SQL syntax, and the result of running migrations. Do not infer that other EF Core providers are ready to use merely because Dapper supports them.
