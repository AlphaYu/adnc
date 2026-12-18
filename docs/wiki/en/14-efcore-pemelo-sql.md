# ADNC Repositories: Dapper and Raw SQL

[GitHub repository](https://github.com/alphayu/adnc)

Use raw SQL for complex queries, provider-specific SQL, or bulk operations that are not a good fit for EF Core. Normally access Dapper through `IEfRepository<TEntity>.AdoQuerier` so application services do not manage database connections separately.

## Querying with Dapper

If no connection has been configured, first access to `AdoQuerier` gives the current `AdncDbContext` connection to the Dapper repository. Pass values as parameters; do not concatenate user input:

```csharp
var rows = await repository.AdoQuerier.QueryAsync<Customer>(
    "SELECT * FROM customer WHERE id = @Id",
    new { Id = id },
    repository.CurrentDbTransaction);
```

`CurrentDbTransaction` may be `null`. To participate in an explicit current EF Core transaction, pass it to Dapper's `transaction` parameter; Dapper does not discover the `DbContext` transaction automatically. Dapper operations do not update EF tracking state or automatically apply EF global query filters, audit logic, or concurrency-token checks.

Inject `IAdoExecuterWithQuerierRepository` directly only when independent connection management or Dapper functionality not exposed by `IEfRepository` is needed. When doing so, set the connection yourself and manage parameterization and transaction passing.

## EF Core raw SQL

Use `ExecuteSqlInterpolatedAsync` for parameterized interpolated writes:

```csharp
var affected = await repository.ExecuteSqlInterpolatedAsync(
    $"UPDATE customer SET nickname = {nickname} WHERE id = {id}");
```

`ExecuteSqlInterpolatedAsync` sends interpolated values as SQL parameters. `ExecuteSqlRawAsync` accepts a raw SQL string; do not concatenate untrusted input into it. The repository's current `ExecuteSqlRawAsync` overload does not take a separate parameter object, so prefer the interpolated method or execute parameterized SQL through Dapper.

Both EF SQL methods execute through the current `DbContext.Database` and can participate in its current explicit transaction. They do not call ADNC's `SaveChanges` audit handling, synchronize tracked entities, or automatically check concurrency tokens. Maintain audit fields, version predicates, and entity state explicitly when needed.
