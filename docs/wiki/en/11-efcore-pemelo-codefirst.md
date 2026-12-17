# ADNC Repository Usage - CodeFirst

[GitHub repository](https://github.com/alphayu/adnc)

This article mainly introduces how to map entities to the database in the`ADNC`framework. The examples are in Code First mode; you can also use DB First mode if needed.All operations in this article take the`Adnc.Demo.Cust`service as an example, and other services are defined in the same way.

> API change: `AddEfRepository` no longer accepts an assembly; use `services.AddEfRepository(lifetime)`. `AddModelConfigurationContributor` still uses the assembly. The multiple-contributor constructor is now `new AdncDbContext(options, modelConfigurationContributors, operater)`. When registering `AdncDbContext` manually, use a factory to select the single- or multiple-`IModelConfigurationContributor` constructor explicitly and avoid DI constructor ambiguity.

## How to map
## The first step is to create an entity
Create an entity (for example,`Customer`) in the`Repository/Entities`directory of the`Adnc.Demo.Cust.Api`project. If using DDD mode, the entity is usually located in the`Adnc.Demo.Xxx.Domain`project.> If developed using the classic three-tier model, the entity needs to directly or indirectly inherit the`Entity`class.
> If developed using the DDD architecture model, the entity needs to directly or indirectly inherit`AggregateRoot`or`DomainEntity`. `Entity` is the infrastructure base class for classic three-tier entities.

```csharp
public abstract class Entity : IEntity<long>
{
    public long Id { get; set; }
}

public abstract class BasicAuditEntity : Entity, IBasicAuditInfo
{
}

public abstract class FullAuditEntity : Entity, IFullAuditInfo
{
}
```
The complete code to create an entity class is as follows:

```csharp
public class Customer : FullAuditEntity
{
    public static readonly int Account_MaxLength = 16;
    public static readonly int Password_Maxlength = 32;
    public static readonly int Nickname_MaxLength = 16;
    public static readonly int Realname_Maxlength = 16;
    
    public string Account { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public string Realname { get; set; } = string.Empty;
    public virtual required Finance FinanceInfo { get; set; }
    public virtual ICollection<TransactionLog>? TransactionLogs { get; set; }
}
```
## The second step is to define the mapping relationship
Create a mapping relationship class in the`Entities/Config`directory, such as`CustomerConfig`> Create a mapping relationship through`fluentapi`.

```csharp
public class CustomerConfig : AbstractEntityTypeConfiguration<Customer>
{
    public override void Configure(EntityTypeBuilder<Customer> builder)
    {
        base.Configure(builder);

        builder.HasOne(d => d.FinanceInfo).WithOne().HasForeignKey<Finance>(d => d.Id).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(d => d.TransactionLogs).WithOne().HasForeignKey(p => p.CustomerId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(x => x.Account).HasMaxLength(Customer.Account_MaxLength);
        builder.Property(x => x.Password).HasMaxLength(Customer.Password_Maxlength);
        builder.Property(x => x.Nickname).HasMaxLength(Customer.Nickname_MaxLength);
        builder.Property(x => x.Realname).HasMaxLength(Customer.Realname_Maxlength);
    }
}
```
In many examples,`CustomerConfig`directly inherits the`IEntityTypeConfiguration<TEntity>`interface. I've encapsulated it a little bit here. Created a`AbstractEntityTypeConfiguration<TEntity>`abstract class. Then our entity relationship mapping class inherits this abstract class. This is mainly done to uniformly handle the mapping of some public feature fields. Such as soft deletion, concurrent column mapping, etc., the code is as follows.

```csharp
public abstract class AbstractEntityTypeConfiguration<TEntity> : IEntityTypeConfiguration<TEntity>
   where TEntity : Entity
{
    public virtual void Configure(EntityTypeBuilder<TEntity> builder)
    {
        var entityType = typeof(TEntity);
        ConfigureKey(builder, entityType);
        ConfigureConcurrency(builder, entityType);
        ConfigureSoftDelete(builder, entityType);
        ConfigureAuditInfo(builder, entityType);
    }
}
```
## The third step is to create the model configuration contributor
Create a`ModelConfigurationContributor`class and inherit the`AbstractModelConfigurationContributor`abstract class. It scans the entity assembly for concrete classes inheriting`Entity`and adds them to the EF model.

```csharp
public class ModelConfigurationContributor : AbstractModelConfigurationContributor
{
    protected override List<Assembly> GetEntityAssemblies() => [GetType().Assembly, typeof(EventTracker).Assembly];

    protected override void SetTableName(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EventTracker>().ToTable("cust_eventtracker");
        modelBuilder.Entity<Customer>().ToTable("cust_customer");
        modelBuilder.Entity<Finance>().ToTable("cust_finance");
        modelBuilder.Entity<TransactionLog>().ToTable("cust_transactionlog");
    }
}
```
## Step 4: Generate migration code and update it to the database
- Set`Adnc.Demo.Cust.Api`as the startup project (the migration command will read the database connection string from this project)
- Open Nuget's package manager console in the VS tool (Tools => Nuget Package Manager => Package Manager Console)
- Execute command`add-migration Update2021030401`. After successful execution, the migration file will be generated in the`Migrations`directory.
- Execute command`update-database`to update to the database.

---

# How entities are associated with the database

`AdncDbContext` applies all registered `IModelConfigurationContributor` implementations when creating the model. All synchronous and asynchronous `SaveChanges` overloads populate audit fields before saving: added entities receive creation information, and added or modified fully audited entities also receive modification information. `ExecuteUpdate` and `ExecuteDelete` bypass `SaveChanges`, so audit fields must be handled separately when calling EF Core bulk operations directly.

If you can help, welcome [star & fork](https://github.com/alphayu/adnc).
