# ADNC Repository Usage - transactions

[GitHub repository](https://github.com/alphayu/adnc)

This article mainly introduces transactions and work units.[EFCore Transactions](https://docs.microsoft.com/zh-cn/ef/core/saving/transactions)

is divided into the following three types:- SaveChanges
- DbContextTransaction
- TransactionScope

By default in EF Core, SaveChanges starts transactions as needed.1. Batch update/deletion of`ExecuteUpdateAsync`,`ExecuteDeleteAsync`, etc. does not go through the EF Core native change tracking process and is not controlled by the SaveChanges transaction.2. CAP transactions are not controlled by the SaveChanges transaction.3. The addition, deletion, modification and query of raw SQL are not controlled by the SaveChanges transaction.4. Implementation constraints related to read-write separation (please refer to "How to Implement Read-Write Separation").

All synchronous and asynchronous `AdncDbContext.SaveChanges` overloads populate audit fields before saving; direct EF Core bulk operations bypass this logic.

`ADNC`centrally controls transactions through`DbContextTransaction`. If the business logic requires multiple addition/deletion/modification operations (for example, ≥ 2 times), it is recommended to explicitly enable transaction control (for example, through interceptors/property declarations).> Master-slave table insertion, master-slave table update, batch addition, batch modification, and batch deletion operations can all be implemented through an add/delete/modify method, and there is no need to explicitly start a transaction.`Adnc.Infra.Repository.EfCore.MySql`implements the`IUnitOfWork`interface of`Adnc.Infra.Repository`. We only need to explicitly declare the interceptor attribute or inject it from the constructor.

## How to use
## Register interceptor`services.AddAppliactionSerivcesWithInterceptors()`This extension method is well implemented. Please refer to the source code for specific implementation.

### Explicitly declare interceptors
The unified declaration of the service interface in the`Adnc.Xxx.Application.Contracts`layer is also declared on the interface.

```csharp
// Local transaction.
[UnitOfWork]
Task<AppSrvResult> UpdateAsync(long id, DeptUpdationDto input);

// CAP transaction/distributed transaction.
[UnitOfWork(Distributed =true)]
Task<AppSrvResult> ProcessPayingAsync(long transactionLogId, long customerId, decimal amount);
```
---
## Free call to start transaction
If you don't like the interceptor to handle transactions or the interceptor to handle transactions cannot meet your needs, you can also enable it freely.

```csharp
unitOfWork.BeginTransaction(distributed: false);
try
{
    // Perform business operations.
    await unitOfWork.CommitAsync();
}
catch (Exception ex)
{
    var failure = unitOfWork.IsStartingUow
        ? await unitOfWork.RollbackAfterFailureAsync(ex)
        : ex;
    if (!ReferenceEquals(failure, ex))
    {
        throw failure;
    }
    throw;
}
```

Start the transaction before the `try` block so that a failed start cannot roll back someone else's transaction. Commit or rollback disposes the transaction and restores the previous automatic-savepoint setting; nested transactions are not supported. A failed commit can have an unknown database outcome, so rollback cannot guarantee that already committed data is undone. Rollback does not restore EF Core's tracked entity state; clear or reload entities as appropriate before reusing the context. `RollbackAfterFailureAsync` is in the `Adnc.Infra.Repository` namespace.

If `SaveChanges` fails during a transaction, the unit of work is marked uncommittable. Even if business code catches the save exception and continues, `Commit`/`CommitAsync` will refuse to commit. Roll back the entire transaction, then clear or reload tracked entities before reusing the `DbContext` as needed.
-

----

If you can help, welcome [star & fork](https://github.com/alphayu/adnc).
