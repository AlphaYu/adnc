# ADNC 仓储：Dapper 与原生 SQL

[GitHub 仓库](https://github.com/alphayu/adnc)

复杂查询、数据库特有 SQL 或不适合 EF Core 的批量操作可使用原生 SQL。通常从 `IEfRepository<TEntity>` 的 `AdoQuerier` 访问 Dapper，避免应用服务单独管理数据库连接。

## 使用 Dapper 查询

若尚未配置连接，首次访问 `AdoQuerier` 时会把 `AdncDbContext` 当前连接交给 Dapper repository。查询值应作为参数传入，不要拼接用户输入：

```csharp
var rows = await repository.AdoQuerier.QueryAsync<Customer>(
    "SELECT * FROM customer WHERE id = @Id",
    new { Id = id },
    repository.CurrentDbTransaction);
```

`CurrentDbTransaction` 可能为 `null`。如果操作必须加入 EF Core 当前显式事务，应将该值传给 Dapper 方法的 `transaction` 参数；Dapper 不会自动从 `DbContext` 发现事务。Dapper 操作不会更新 EF 跟踪状态，也不会自动应用 EF 全局查询过滤器、审计逻辑或并发令牌检查。

只有在确实需要独立控制连接或使用 `IEfRepository` 未暴露的 Dapper 能力时，才考虑直接注入 `IAdoExecuterWithQuerierRepository`。直接使用时需自行设置连接，并负责参数化和事务传递。

## EF Core 原生 SQL

`ExecuteSqlInterpolatedAsync` 适用于插值参数化的写操作：

```csharp
var affected = await repository.ExecuteSqlInterpolatedAsync(
    $"UPDATE customer SET nickname = {nickname} WHERE id = {id}");
```

`ExecuteSqlInterpolatedAsync` 会把插值值作为 SQL 参数。`ExecuteSqlRawAsync` 接收原始 SQL 字符串；不要把不可信输入直接拼接到字符串中。仓储当前的 `ExecuteSqlRawAsync` 不提供独立参数参数，可优先使用插值版本或通过 Dapper 参数化执行。

这两个 EF SQL 方法通过当前 `DbContext.Database` 执行，并可参与当前显式 EF 事务；它们不调用 ADNC 的 `SaveChanges` 审计处理，不会同步跟踪实体，也不会自动执行并发令牌检查。必要时应手动维护审计字段、版本条件和实体状态。
