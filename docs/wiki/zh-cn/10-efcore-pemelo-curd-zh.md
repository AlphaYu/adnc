# ADNC 仓储：EF Core 基础操作

[GitHub 仓库](https://github.com/alphayu/adnc)

ADNC 的仓储基础接口位于 `Adnc.Infra.Repository`，EF Core 实现位于 `Adnc.Infra.Repository.EfCore`。应用服务通常注入 `IEfRepository<TEntity>`；只需通用增删改查接口时，也可使用 `IEfBasicRepository<TEntity>`。Dapper 能力通过 `IEfRepository<TEntity>.AdoQuerier` 提供，详见 [执行原生 SQL](14-efcore-pemelo-sql-zh.md)。

## 跟踪式增删改

`InsertAsync`、`InsertRangeAsync`、`UpdateAsync`、`UpdateRangeAsync`、`DeleteAsync(entity)` 和 `DeleteRangeAsync` 最终都会调用共享 `DbContext` 的 `SaveChangesAsync`。因此它们保存的是**整个上下文**中的待处理更改，返回值也是本次 `SaveChangesAsync` 的结果，不只是传入实体数量。它们不会提交调用方已开启的显式事务。

| 方法 | 当前行为 |
| --- | --- |
| `InsertAsync` / `InsertRangeAsync` | 将实体加入跟踪并保存。批量方法即使集合为空也会调用保存。 |
| `UpdateAsync` / `UpdateRangeAsync` | 实体必须已跟踪，且不能处于 `Added` 或 `Deleted` 状态；调用保存，不会强制把所有列标记为已修改。 |
| `DeleteAsync(entity)` / `DeleteRangeAsync` | 保存上下文中的待处理更改；软删除实体的额外规则见下文。 |

示例：默认查询不跟踪实体，更新前需显式启用跟踪。

```csharp
var entity = await repository.FetchAsync(
    x => x.Id == id,
    noTracking: false);

entity.Name = "updated";
await repository.UpdateAsync(entity);
```

跟踪式更新由 EF Core 的变更跟踪决定实际写入哪些映射属性。若实体的 `RowVersion` 已配置为并发令牌，EF Core 会在实际生成的 UPDATE 中检查原始版本；冲突时抛出 `DbUpdateConcurrencyException`。

## 软删除与物理删除

`AdncDbContext.SaveChanges` 会把模型中包含布尔型 `IsDeleted` 属性的已删除实体转换为软删除。仓储的 `DeleteAsync(entity)` 和 `DeleteRangeAsync` 对软删除实体有额外约束：

- 软删除实体必须已被当前 `DbContext` 跟踪；否则抛出 `ArgumentException`。
- 批量删除会先验证所有软删除实体，再改变任何实体的状态，避免验证失败时只删除了部分实体。
- 删除目标实体时，其尚未保存的业务属性修改会被丢弃；只更新 `IsDeleted` 和修改审计字段。上下文中其他实体的待处理修改仍会照常保存。
- 若实体仍处于 `Added` 状态，EF Core 会取消该实体的新增，而不是软删除数据库中的记录。
- 不含 `IsDeleted` 映射属性的实体仍执行物理删除；这些实体仍可传入未跟踪实例。

直接对 `DbContext` 调用 `Remove` 后再保存，也会经过 `AdncDbContext` 的软删除转换逻辑。使用仓储方法时请遵守上述跟踪要求。

## 直接批量操作

`ExecuteUpdateAsync` 和 `ExecuteDeleteAsync` 直接执行数据库操作，不通过变更跟踪，也不调用 `SaveChanges`。它们不会保存同一上下文中的其他待处理更改，也不会同步已跟踪实体。

```csharp
var affected = await repository.ExecuteUpdateAsync(
    x => x.Id == id,
    setters => setters.SetProperty(x => x.Name, "updated"));
```

`ExecuteUpdateAsync` 对完整审计实体会追加 `ModifyBy`、`ModifyTime`。`ExecuteDeleteAsync` 对含 `IsDeleted` 属性的实体执行软删除，并更新可用的修改审计字段；其他实体执行物理删除。两者都会遵守查询上的全局过滤器，返回受影响行数。

批量操作不会自动检查并发令牌。需要乐观并发时，应在筛选条件中加入调用方持有的原始 `RowVersion`，并将受影响行数为 `0` 视为版本不匹配。批量操作也不会刷新跟踪对象；对同一记录混用批量和跟踪操作前，应先处理待保存的修改，必要时重新加载实体。

## 查询

`GetQueryable` 和 `FetchAsync` 默认使用 `AsNoTracking`；需要修改查询结果时传入 `noTracking: false`。在应用了 `AbstractEntityTypeConfiguration<TEntity>` 的实体上，软删除全局过滤器默认隐藏已删除记录；查询这类记录可使用 EF Core 的 `IgnoreQueryFilters()`。`writeDb: true` 会为查询添加仓储的主库路由标记，具体行为取决于数据库代理和读写分离配置。

> `ExecuteUpdateAsync`、`ExecuteDeleteAsync` 的详细注意事项和事务边界见本目录的事务文档。
