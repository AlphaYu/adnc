# ADNC Repositories: Saving and Transactions

[GitHub repository](https://github.com/alphayu/adnc)

Relational EF Core providers normally create a transaction for a single `SaveChanges`. ADNC repository `Insert*`, tracked `Update*`, and entity-based `Delete*` methods call `SaveChangesAsync`; EF Core normally places the commands from one save in a single database transaction.

Use `IUnitOfWork` when one business operation calls multiple repository methods and all of their saves must commit or roll back together. The unit-of-work transaction does not call `SaveChanges` automatically: repository methods still save, while the unit of work commits or rolls back the transaction.

## Declarative unit of work

The application-service interceptor handles `[UnitOfWork]`. Put the attribute on a service-interface method invoked through the application-service proxy:

```csharp
// Local database transaction
[UnitOfWork]
Task<AppSrvResult> UpdateAsync(long id, DeptUpdationDto input);

// Use the CAP-integrated transaction only when this method publishes a CAP message
[UnitOfWork(Distributed = true)]
Task<AppSrvResult> ProcessAsync(long id);
```

The MySQL and SQL Server provider modules register their corresponding `IUnitOfWork`. `Distributed = true` uses the CAP transaction factory registered by that provider and disables EF automatic savepoints; it is not a general distributed transaction across arbitrary databases. Do not set `Distributed = true` on methods that only perform ordinary database work and publish no CAP message.

## Manual transactions

```csharp
unitOfWork.BeginTransaction();
try
{
    await repository.UpdateAsync(entity); // saves inside the active transaction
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

Start the transaction successfully before entering the `try` block. `BeginTransaction` fails if a transaction is already active. `CommitAsync` commits only; it does not save pending changes for the caller. The unit of work disposes the transaction after commit or rollback, and nested transactions are not supported.

Local transactions normally retain EF Core automatic savepoints. If the provider does not support savepoints or automatic savepoints are disabled, a failed `SaveChanges` makes the unit of work refuse to commit; roll back the transaction. `Distributed = true` disables automatic savepoints, so roll back the whole transaction after a failed save. Database rollback does not restore the in-memory state of tracked EF Core entities; reload or clear tracking as appropriate before reusing the `DbContext`.

After a commit failure, the final database outcome may be unknown; do not assume a subsequent rollback necessarily undoes a commit.

## Bulk operations, raw SQL, and transactions

`ExecuteUpdateAsync`, `ExecuteDeleteAsync`, and direct SQL bypass `SaveChanges`, so they are not covered by the automatic transaction boundary for one save. They can still participate in an explicit current database transaction. When using `AdoQuerier` (Dapper), explicitly pass `CurrentDbTransaction` to join the current EF transaction. CAP message transactions must be started through the provider's CAP-integrated transaction factory.
