namespace Adnc.Infra.Repository.EfCore.Repositories;

/// <summary>
/// Abstract base class for EF repositories.
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public abstract class AbstractEfRepository<TEntity>(AdncDbContext dbContext) : IRepository<TEntity>,IEfBaseRepository<TEntity>
   where TEntity : class
{
    protected virtual AdncDbContext DbContext { get; } = dbContext;

    public virtual IQueryable<TEntity> GetQueryable(bool writeDb = false, bool noTracking = true)
        => GetDbSet(writeDb, noTracking);

    public virtual async Task<int> InsertAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await DbContext.Set<TEntity>().AddAsync(entity, cancellationToken);
        return await DbContext.SaveChangesAsync(cancellationToken);
    }

    public virtual async Task<int> InsertRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        await DbContext.Set<TEntity>().AddRangeAsync(entities, cancellationToken);
        return await DbContext.SaveChangesAsync(cancellationToken);
    }

    public virtual async Task<bool> AnyAsync(Expression<Func<TEntity, bool>> whereExpression, bool writeDb = false, CancellationToken cancellationToken = default)
    {
        var dbSet = GetDbSet<TEntity>(writeDb, noTracking: true);
        if (writeDb)
        {
            dbSet = dbSet.TagWith(RepositoryConsts.MAXSCALE_ROUTE_TO_MASTER);
        }

        return await dbSet.AnyAsync(whereExpression, cancellationToken);
    }

    public virtual async Task<int> CountAsync(Expression<Func<TEntity, bool>> whereExpression, bool writeDb = false, CancellationToken cancellationToken = default)
    {
        var dbSet = GetDbSet<TEntity>(writeDb, noTracking: true);
        if (writeDb)
        {
            dbSet = dbSet.TagWith(RepositoryConsts.MAXSCALE_ROUTE_TO_MASTER);
        }

        return await dbSet.CountAsync(whereExpression, cancellationToken);
    }

    public virtual Task<int> UpdateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        foreach (var entity in entities)
        {
            var entry = DbContext.Entry(entity);
            if (entry.State == EntityState.Detached)
            {
                throw new ArgumentException($"Entity is not being tracked; this bulk-update method cannot be used.");
            }

            if (entry.State == EntityState.Added || entry.State == EntityState.Deleted)
            {
                throw new ArgumentException($"{nameof(entity)}, entity state is {nameof(entry.State)}");
            }
        }

        return UpdateInternalAsync(cancellationToken);
    }

    public virtual Task<int> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        // Get entity state
        var entry = DbContext.Entry(entity);

        // Entity is not tracked; caller must specify which columns to update
        if (entry.State == EntityState.Detached)
        {
            throw new ArgumentException($"Entity is not being tracked; you must specify which columns to update.");
        }

        // Entity is Added or Deleted — should never happen in ADNC, but guard anyway
        if (entry.State == EntityState.Added || entry.State == EntityState.Deleted)
        {
            throw new ArgumentException($"{nameof(entity)}, entity state is {nameof(entry.State)}");
        }

        return UpdateInternalAsync(cancellationToken);
    }

    public virtual Task<int> DeleteAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        EnsureSoftDeleteEntityIsTracked(entity, nameof(entity));
        DbContext.Remove(entity);
        return DbContext.SaveChangesAsync(cancellationToken);
    }

    public virtual async Task<int> DeleteRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entities);
        var entityList = entities.ToArray();
        foreach (var entity in entityList)
        {
            EnsureSoftDeleteEntityIsTracked(entity, nameof(entities));
        }

        DbContext.RemoveRange(entityList);
        return await DbContext.SaveChangesAsync(cancellationToken);
    }

    private void EnsureSoftDeleteEntityIsTracked(TEntity entity, string parameterName)
    {
        var entry = DbContext.Entry(entity);
        if (entry.State == EntityState.Detached
            && entry.Metadata.FindProperty(nameof(ISoftDelete.IsDeleted)) is not null)
        {
            throw new ArgumentException("Soft-delete entities must be tracked before deletion.", parameterName);
        }
    }

    protected virtual IQueryable<TEntity> GetDbSet(bool writeDb, bool noTracking)
        => GetDbSet<TEntity>(writeDb, noTracking);

    protected virtual IQueryable<TSource> GetDbSet<TSource>(bool writeDb, bool noTracking)
        where TSource : class
    {
        if (noTracking && writeDb)
        {
            return DbContext.Set<TSource>().AsNoTracking().TagWith(RepositoryConsts.MAXSCALE_ROUTE_TO_MASTER);
        }
        else if (noTracking)
        {
            return DbContext.Set<TSource>().AsNoTracking();
        }
        else if (writeDb)
        {
            return DbContext.Set<TSource>().TagWith(RepositoryConsts.MAXSCALE_ROUTE_TO_MASTER);
        }
        else
        {
            return DbContext.Set<TSource>();
        }
    }

    protected async Task<int> UpdateInternalAsync(CancellationToken cancellationToken = default) =>
        await DbContext.SaveChangesAsync(cancellationToken);

    protected virtual Expression<Func<TEntity, bool>> CreateKeyPredicate(long keyValue)
    {
        var keyPropertyName = GetLongPrimaryKeyName();
        var parameter = Expression.Parameter(typeof(TEntity), "entity");
        var keyProperty = Expression.Call(
            typeof(EF),
            nameof(EF.Property),
            [typeof(long)],
            parameter,
            Expression.Constant(keyPropertyName));
        var equality = Expression.Equal(keyProperty, Expression.Constant(keyValue));
        return Expression.Lambda<Func<TEntity, bool>>(equality, parameter);
    }

    private string GetLongPrimaryKeyName()
    {
        var entityType = DbContext.Model.FindEntityType(typeof(TEntity))
            ?? throw new InvalidOperationException($"Entity type '{typeof(TEntity).FullName}' is not part of the EF model.");
        var key = entityType.FindPrimaryKey();
        if (key is null || key.Properties.Count != 1 || key.Properties[0].ClrType != typeof(long))
        {
            throw new InvalidOperationException($"Entity type '{entityType.DisplayName()}' must have a single long primary key.");
        }

        return key.Properties[0].Name;
    }
}
