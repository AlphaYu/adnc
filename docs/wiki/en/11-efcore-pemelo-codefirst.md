# ADNC Repositories: Entity Mapping and Code First

[GitHub repository](https://github.com/alphayu/adnc)

ADNC uses EF Core model-configuration contributors to discover entities and apply mappings. At startup, an EF Core provider module registers `AdncDbContext`, repositories, the unit of work, and an `IModelConfigurationContributor`.

## Entities and configurations

Entities in classic layered services usually inherit `Entity`; DDD services use their domain aggregate/entity base types. `AbstractModelConfigurationContributor` discovers concrete `Entity` subclasses in the entity assembly and applies `IEntityTypeConfiguration<TEntity>` implementations from the configuration assembly.

```csharp
public sealed class CustomerConfig : AbstractEntityTypeConfiguration<Customer>
{
    public override void Configure(EntityTypeBuilder<Customer> builder)
    {
        base.Configure(builder);
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.HasMany(x => x.Orders).WithOne().HasForeignKey(x => x.CustomerId);
    }
}
```

Prefer inheriting from `AbstractEntityTypeConfiguration<TEntity>` and calling `base.Configure(builder)`. It configures the long primary key and applies shared conventions when matching properties exist in the EF model:

- A `byte[] RowVersion` is configured as a database-generated concurrency token (`IsRowVersion`, `ValueGeneratedOnAddOrUpdate`).
- A Boolean `IsDeleted` property gets a default value and a global filter that hides deleted rows.
- Creation and modification audit properties follow ADNC's property-name and type conventions. Missing paired properties or invalid types cause an error.

If a configuration implements `IEntityTypeConfiguration<TEntity>` directly without calling the base configuration, configure these conventions yourself. Implementing `IConcurrency` alone does not ensure the property is mapped or configured as a concurrency token.

## Model configuration contributors

Implement `IModelConfigurationContributor` in the Repository project, or inherit from `AbstractModelConfigurationContributor`, to define the entity assembly, configuration assembly, and table names. The standard MySQL and SQL Server modules register the contributor through `AddModelConfigurationContributor(RepositoryLayerAssembly)`. A modulith host can register multiple contributors and use the `AdncDbContext` constructor that accepts a collection.

```csharp
public sealed class ModelConfigurationContributor : AbstractModelConfigurationContributor
{
    protected override Assembly GetEntityAssembly() => typeof(Customer).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
        => modelBuilder.Entity<Customer>().ToTable("customer");
}
```

`AddModelConfigurationContributor` expects at most one concrete contributor in the supplied assembly; if none is found, it registers a null contributor. Entity discovery is limited to concrete `Entity` subclasses, not arbitrary CLR types.

## Save behavior

All synchronous and asynchronous `AdncDbContext.SaveChanges` overloads populate audit values before EF Core saves: added entities receive creation identity/time, and added or modified fully audited entities receive modification identity/time. Soft-delete conversion also runs before saving.

`ExecuteUpdateAsync` and `ExecuteDeleteAsync` bypass `SaveChanges`. ADNC repository bulk updates append modification fields for fully audited entities, and bulk soft deletes update available modification-audit fields. Do not expect audit values to be populated automatically when using EF Core bulk APIs directly or issuing raw SQL.

## Migrations

The startup project supplies configuration and the connection string; the Repository/Migrations project containing the `AdncDbContext` model stores the migration. Replace the project paths for the target service:

```powershell
dotnet ef migrations add AddCustomer --project <Repository-or-Migrations.csproj> --startup-project <Api.csproj> --context AdncDbContext
dotnet ef database update --project <Repository-or-Migrations.csproj> --startup-project <Api.csproj> --context AdncDbContext
```

When changing providers, use the matching provider/migrations project and verify the migration against that database. Migrations generated for different providers are not interchangeable.
