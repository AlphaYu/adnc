namespace Adnc.Infra.Repository.EfCore.Repositories;

/// <summary>
/// Abstract base class for EF repositories.
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public abstract class AbstractEfRepository<TEntity>(AdncDbContext dbContext) : IRepository<TEntity>,IEfBaseRepository<TEntity>
   where TEntity : Entity, IEfEntity<long>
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
        DbContext.Remove(entity);
        return DbContext.SaveChangesAsync(cancellationToken);
    }

    public virtual async Task<int> DeleteRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
    {
        DbContext.RemoveRange(entities);
        return await DbContext.SaveChangesAsync(cancellationToken);
    }

    protected virtual IQueryable<TEntity> GetDbSet(bool writeDb, bool noTracking)
        => GetDbSet<TEntity>(writeDb, noTracking);

    protected virtual IQueryable<TSource> GetDbSet<TSource>(bool writeDb, bool noTracking)
        where TSource : Entity, IEfEntity<long>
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
}
