# ADNC 仓储：切换 EF Core 数据库 provider

[GitHub 仓库](https://github.com/alphayu/adnc)

当前仓库提供 MySQL 和 SQL Server 两套 EF Core provider 注册实现，分别位于 `Adnc.Infra.Repository.EfCore.Mysql` 和 `Adnc.Infra.Repository.EfCore.SqlServer`。Dapper 支持的数据库范围不代表 EF Core provider 也已实现；切换 provider 还需要对应 EF provider、迁移项目和 CAP 存储配置。

## 默认配置

`AbstractAppRegistrar.AddEFCoreModule()` 当前默认读取 `Mysql:ConnectionString`，并调用 `AddEfCoreMySqlModule`。它使用 `RepositoryLayerAssembly` 注册模型配置贡献者，并根据 Repository 程序集名称选择默认迁移程序集。

## 切换到 SQL Server

在应用 registrar 中覆写 `AddEFCoreModule`，使用 SQL Server 连接字符串和 `AddEfCoreSqlServerModule`：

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

确保应用项目引用 `Adnc.Infra.Repository.EfCore.SqlServer`，迁移项目也使用相同 provider。按需添加对应的 SQL Server health-check provider，并将连接字符串放在密钥管理系统或环境配置中，不要提交真实凭据。

如果使用 CAP，数据库 provider 与 CAP 存储必须一致。基类 `AddCapEventBus` 根据 `DbTypes` 选择对应的连接字符串及 CAP provider：`MYSQL` 使用 `Mysql:ConnectionString`，`SQLSERVER` 使用 `SqlServer:ConnectionString`。其他数据库类型目前不支持 CAP 存储，调用时会明确抛出 `NotSupportedException`。

## 按服务选择 provider

每个独立服务可以引用并注册自己的 provider 包，因此不同服务可以使用不同数据库。模块化主机共享同一个 `AdncDbContext` 时则只能为该上下文选定一个 provider；不要在同一个上下文上同时配置 MySQL 和 SQL Server。

更换数据库不只是替换连接字符串：还要检查 provider 包引用、迁移程序集、CAP 存储、健康检查、命名约定、SQL 语法和迁移执行结果。当前仓库不能据此推断其他 EF Core provider 已可直接使用。
