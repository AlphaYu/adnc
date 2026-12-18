# ADNC 仓储：保存与事务

[GitHub 仓库](https://github.com/alphayu/adnc)

EF Core 关系型 provider 通常会为单次 `SaveChanges` 自动创建事务。ADNC 仓储的 `Insert*`、跟踪式 `Update*` 和实体式 `Delete*` 都调用 `SaveChangesAsync`；一次保存中的多条 EF 命令通常由 EF Core 放在同一数据库事务中。

若一个业务操作调用多个仓储方法，而这些保存必须一起提交或回滚，应显式使用 `IUnitOfWork`。工作单元开启的事务不会自动调用 `SaveChanges`：仓储方法仍负责保存，工作单元负责提交或回滚事务。

## 声明式工作单元

`[UnitOfWork]` 由应用服务拦截器处理。特性应放在通过应用服务代理调用的服务接口方法上：

```csharp
// 本地数据库事务
[UnitOfWork]
Task<AppSrvResult> UpdateAsync(long id, DeptUpdationDto input);

// 仅在该方法会发布 CAP 消息时启用 CAP 集成事务
[UnitOfWork(Distributed = true)]
Task<AppSrvResult> ProcessAsync(long id);
```

MySQL 和 SQL Server 的 provider 模块分别注册对应的 `IUnitOfWork`。`Distributed = true` 使用该 provider 注册的 CAP 事务工厂，并关闭 EF 自动保存点；它不是任意跨多个数据库的通用分布式事务。没有发布 CAP 消息的方法不应仅为了普通数据库操作设置 `Distributed = true`。

## 手动事务

```csharp
unitOfWork.BeginTransaction();
try
{
    await repository.UpdateAsync(entity); // 保存到当前事务
    await anotherRepository.InsertAsync(otherEntity);
    await unitOfWork.CommitAsync();
}
catch (Exception ex)
{
    var failure = await unitOfWork.RollbackAfterFailureAsync(ex);
    if (!ReferenceEquals(failure, ex))
    {
        throw failure;
    }

    throw;
}
```

在 `try` 之前成功开启事务；重复开启或已有当前事务时，`BeginTransaction` 会失败。`CommitAsync` 只提交事务，不替调用方保存变更。成功提交或回滚后，工作单元会释放事务；不支持嵌套事务。

本地事务通常保留 EF Core 自动保存点。若 provider 不支持保存点或自动保存点被禁用，`SaveChanges` 失败后工作单元会拒绝提交，必须回滚。`Distributed = true` 会禁用自动保存点，因此保存失败后应回滚整个事务。数据库回滚不会恢复 EF Core 已跟踪实体的内存状态；复用 `DbContext` 前应按需重新加载或清理跟踪状态。

提交失败时，数据库最终是否已提交可能无法确定，不能假设随后回滚一定撤销了提交。

## 批量操作、原生 SQL 与事务

`ExecuteUpdateAsync`、`ExecuteDeleteAsync` 和直接 SQL 不经过 `SaveChanges`，所以不受 `SaveChanges` 自动创建事务的单次保存边界约束；但它们可以参与显式的当前数据库事务。若使用 `AdoQuerier`（Dapper），必须显式传入 `CurrentDbTransaction` 才能加入 EF 当前事务。CAP 消息事务需要通过相应 provider 的 CAP 集成事务工厂建立。
