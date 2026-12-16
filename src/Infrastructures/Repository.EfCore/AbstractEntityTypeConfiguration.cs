namespace Adnc.Infra.Repository.EfCore;

public abstract class AbstractEntityTypeConfiguration<TEntity> : IEntityTypeConfiguration<TEntity>
   where TEntity : class
{
    public virtual void Configure(EntityTypeBuilder<TEntity> builder)
    {
        var entityType = typeof(TEntity);
        ConfigureKey(builder, entityType);
        ConfigureConcurrency(builder, entityType);
        ConfigureSoftDelete(builder, entityType);
        ConfigureAuditInfo(builder, entityType);
    }

    protected virtual void ConfigureKey(EntityTypeBuilder<TEntity> builder, Type entityType)
    {
        var idProperty = builder.Metadata.FindProperty(nameof(IEntity<long>.Id));
        if (idProperty is null || idProperty.ClrType != typeof(long))
        {
            throw new InvalidOperationException($"Entity type '{entityType.FullName}' must have a long '{nameof(IEntity<long>.Id)}' property.");
        }

        builder.HasKey(idProperty.Name);
        builder.Property(idProperty.Name).HasColumnOrder(1).ValueGeneratedNever();
    }

    protected virtual void ConfigureConcurrency(EntityTypeBuilder<TEntity> builder, Type entityType)
    {
        var rowVersionProperty = builder.Metadata.FindProperty(nameof(IConcurrency.RowVersion));
        if (rowVersionProperty is not null)
        {
            if (rowVersionProperty.ClrType != typeof(byte[]))
            {
                throw new InvalidOperationException($"'{nameof(IConcurrency.RowVersion)}' on '{entityType.FullName}' must be a byte array.");
            }

            builder.Property(rowVersionProperty.Name).IsRequired().IsRowVersion().ValueGeneratedOnAddOrUpdate().HasColumnOrder(98);
        }
    }

    protected virtual void ConfigureSoftDelete(EntityTypeBuilder<TEntity> builder, Type entityType)
    {
        var isDeletedProperty = builder.Metadata.FindProperty(nameof(ISoftDelete.IsDeleted));
        if (isDeletedProperty is not null)
        {
            if (isDeletedProperty.ClrType != typeof(bool))
            {
                throw new InvalidOperationException($"'{nameof(ISoftDelete.IsDeleted)}' on '{entityType.FullName}' must be a bool.");
            }

            builder.Property(isDeletedProperty.Name)
                       .HasDefaultValue(false)
                       .HasColumnOrder(99);
            builder.HasQueryFilter(CreateSoftDeleteFilter());
        }
    }

    protected virtual void ConfigureAuditInfo(EntityTypeBuilder<TEntity> builder, Type entityType)
    {
        var createByProperty = builder.Metadata.FindProperty(nameof(IBasicAuditInfo.CreateBy));
        var createTimeProperty = builder.Metadata.FindProperty(nameof(IBasicAuditInfo.CreateTime));
        if ((createByProperty is null) != (createTimeProperty is null))
        {
            throw new InvalidOperationException($"Entity type '{entityType.FullName}' must define both basic audit properties.");
        }

        if (createByProperty is not null)
        {
            if (createByProperty.ClrType != typeof(long) || createTimeProperty!.ClrType != typeof(DateTime))
            {
                throw new InvalidOperationException($"Basic audit properties on '{entityType.FullName}' must be long and DateTime.");
            }

            builder.Property(createByProperty.Name).HasColumnOrder(100);
            builder.Property(createTimeProperty.Name).HasColumnOrder(101);
        }

        var modifyByProperty = builder.Metadata.FindProperty(nameof(IFullAuditInfo.ModifyBy));
        var modifyTimeProperty = builder.Metadata.FindProperty(nameof(IFullAuditInfo.ModifyTime));
        if ((modifyByProperty is null) != (modifyTimeProperty is null))
        {
            throw new InvalidOperationException($"Entity type '{entityType.FullName}' must define both modification audit properties.");
        }

        if (modifyByProperty is not null)
        {
            if (modifyByProperty.ClrType != typeof(long) || modifyTimeProperty!.ClrType != typeof(DateTime))
            {
                throw new InvalidOperationException($"Modification audit properties on '{entityType.FullName}' must be long and DateTime.");
            }

            builder.Property(modifyByProperty.Name).HasColumnOrder(102);
            builder.Property(modifyTimeProperty.Name).HasColumnOrder(103);
        }
    }

    private static Expression<Func<TEntity, bool>> CreateSoftDeleteFilter()
    {
        var entity = Expression.Parameter(typeof(TEntity), "entity");
        var isDeleted = Expression.Call(
            typeof(EF),
            nameof(EF.Property),
            [typeof(bool)],
            entity,
            Expression.Constant(nameof(ISoftDelete.IsDeleted)));
        return Expression.Lambda<Func<TEntity, bool>>(Expression.Not(isDeleted), entity);
    }
}
