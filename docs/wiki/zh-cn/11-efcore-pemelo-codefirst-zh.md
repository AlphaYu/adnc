# ADNC 仓储：实体映射与 Code First

[GitHub 仓库](https://github.com/alphayu/adnc)

ADNC 使用 EF Core 模型配置贡献者发现实体并应用映射。服务启动时，EF Core provider 模块会注册 `AdncDbContext`、仓储、工作单元以及 `IModelConfigurationContributor`。

## 实体与配置

经典分层服务中的实体通常继承 `Entity`；DDD 服务中的聚合根和实体使用各自的领域基类。当前 `AbstractModelConfigurationContributor` 从实体程序集发现具体的 `Entity` 子类，并从配置程序集应用 `IEntityTypeConfiguration<TEntity>`。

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

建议继承 `AbstractEntityTypeConfiguration<TEntity>` 并调用 `base.Configure(builder)`。它配置长整型主键，并根据实体模型中的属性应用公共规则：

- `RowVersion` 为 `byte[]` 时，配置为数据库生成的并发令牌（`IsRowVersion`、`ValueGeneratedOnAddOrUpdate`）。
- 存在布尔型 `IsDeleted` 时，配置默认值及隐藏已删除行的全局查询过滤器。
- 创建、修改审计字段按 ADNC 的属性名及类型约定配置。成对字段缺失或类型错误会报错。

如果直接实现 `IEntityTypeConfiguration<TEntity>` 而不调用上述基类配置，需要自行配置这些约定。实现 `IConcurrency` 接口本身不会自动保证模型已映射并启用并发令牌。

## 模型配置贡献者

在 Repository 项目中实现 `IModelConfigurationContributor`，或继承 `AbstractModelConfigurationContributor`，以限定实体程序集、配置程序集和表名。标准 MySQL/SQL Server 模块通过 `AddModelConfigurationContributor(RepositoryLayerAssembly)` 注册该贡献者；模块化主机可以注册多个贡献者，并使用支持多个贡献者的 `AdncDbContext` 构造函数。

```csharp
public sealed class ModelConfigurationContributor : AbstractModelConfigurationContributor
{
    protected override Assembly GetEntityAssembly() => typeof(Customer).Assembly;

    protected override void SetTableName(ModelBuilder modelBuilder)
        => modelBuilder.Entity<Customer>().ToTable("customer");
}
```

`AddModelConfigurationContributor` 要求传入程序集至多有一个具体贡献者；未找到时注册空贡献者。实体扫描规则是具体的 `Entity` 子类，不等同于扫描任意 CLR 类型。

## 保存行为

`AdncDbContext` 的同步和异步 `SaveChanges` 重载都会在 EF Core 保存前填充审计值：新增实体设置创建人/时间；新增或修改的完整审计实体设置修改人/时间。软删除转换也在保存前执行。

`ExecuteUpdateAsync`、`ExecuteDeleteAsync` 不经过 `SaveChanges`。ADNC 仓储的批量更新会追加完整审计实体的修改字段，批量软删除也会维护可用的修改审计字段；直接使用 EF Core 批量 API 或原生 SQL 时，不应假设会自动填充审计值。

## 迁移

迁移由启动项目提供配置和连接字符串，由包含 `AdncDbContext` 模型配置的 Repository/Migrations 项目保存迁移。请按实际服务替换项目路径：

```powershell
dotnet ef migrations add AddCustomer --project <Repository-or-Migrations.csproj> --startup-project <Api.csproj> --context AdncDbContext
dotnet ef database update --project <Repository-or-Migrations.csproj> --startup-project <Api.csproj> --context AdncDbContext
```

更改 provider 时应使用对应 provider 的迁移项目和数据库验证迁移结果；不同 provider 生成的迁移不应视为可互换。
