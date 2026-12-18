# ADNC Repositories: EF Core Basics

[GitHub repository](https://github.com/alphayu/adnc)

Repository abstractions live in `Adnc.Infra.Repository`; the EF Core implementation is in `Adnc.Infra.Repository.EfCore`. Application services normally inject `IEfRepository<TEntity>`. Use `IEfBasicRepository<TEntity>` when only the basic repository API is needed. Dapper access is exposed through `IEfRepository<TEntity>.AdoQuerier`; see [Executing raw SQL](14-efcore-pemelo-sql.md).

## Tracked operations

`InsertAsync`, `InsertRangeAsync`, `UpdateAsync`, `UpdateRangeAsync`, `DeleteAsync(entity)`, and `DeleteRangeAsync` eventually call `SaveChangesAsync` on the shared `DbContext`. They therefore save **all pending changes in that context**, and return the result of that `SaveChangesAsync`, not merely the number of supplied entities. They do not commit an explicit transaction owned by the caller.

| Method | Current behavior |
| --- | --- |
| `InsertAsync` / `InsertRangeAsync` | Add entities to tracking and save. The range method calls save even for an empty collection. |
| `UpdateAsync` / `UpdateRangeAsync` | Entities must be tracked and cannot be in the `Added` or `Deleted` state. The methods save changes; they do not force every column to be modified. |
| `DeleteAsync(entity)` / `DeleteRangeAsync` | Save pending context changes; soft-deletable entities have additional rules below. |

Queries are no-tracking by default, so enable tracking when the result will be updated:

```csharp
var entity = await repository.FetchAsync(
    x => x.Id == id,
    noTracking: false);

entity.Name = "updated";
await repository.UpdateAsync(entity);
```

EF Core change tracking determines which mapped properties are written. If `RowVersion` is configured as a concurrency token, EF Core checks its original value in an actual generated UPDATE and throws `DbUpdateConcurrencyException` on a conflict.

## Soft and physical deletes

Before saving, `AdncDbContext` converts deleted entities whose EF model contains a Boolean `IsDeleted` property into soft deletes. The repository methods `DeleteAsync(entity)` and `DeleteRangeAsync` apply additional rules to soft-deletable entities:

- The entity must be tracked by the current `DbContext`; otherwise an `ArgumentException` is thrown.
- A range delete validates every soft-deletable entity before changing any entity state, so validation failure does not partially mark the range as deleted.
- Unsaved business-property changes on the delete target are discarded. Only `IsDeleted` and modification-audit fields are updated. Pending changes on other context entities are still saved normally.
- If an entity is still in the `Added` state, EF Core cancels the insert rather than soft-deleting a database row.
- Entities without a mapped `IsDeleted` property are physically deleted and may still be passed as detached instances.

Calling `Remove` on the `DbContext` and then saving also uses the `AdncDbContext` soft-delete conversion. Follow the tracking requirements above when using the repository delete methods.

## Set-based operations

`ExecuteUpdateAsync` and `ExecuteDeleteAsync` execute directly against the database. They do not use change tracking or call `SaveChanges`; pending changes elsewhere in the context are not saved, and tracked instances are not synchronized.

```csharp
var affected = await repository.ExecuteUpdateAsync(
    x => x.Id == id,
    setters => setters.SetProperty(x => x.Name, "updated"));
```

For fully audited entities, `ExecuteUpdateAsync` appends `ModifyBy` and `ModifyTime`. `ExecuteDeleteAsync` soft-deletes entities with a mapped `IsDeleted` property and updates available modification-audit fields; other entities are physically deleted. Query filters apply, and both methods return the number of affected rows.

Bulk operations do not automatically check concurrency tokens. For optimistic concurrency, include the caller's original `RowVersion` in the predicate and treat zero affected rows as a version mismatch. Bulk operations also do not refresh tracked objects; before mixing bulk and tracked operations on the same row, handle pending changes and reload the entity if needed.

## Queries

`GetQueryable` and `FetchAsync` use `AsNoTracking` by default; pass `noTracking: false` when the result will be modified. Entities configured through `AbstractEntityTypeConfiguration<TEntity>` receive a global soft-delete filter by default; use EF Core's `IgnoreQueryFilters()` when you need to query deleted rows. `writeDb: true` adds the repository's primary-database routing tag; the actual routing depends on the database proxy and read/write-splitting configuration.

See the transaction article in this directory for set-based-operation and transaction boundaries.
