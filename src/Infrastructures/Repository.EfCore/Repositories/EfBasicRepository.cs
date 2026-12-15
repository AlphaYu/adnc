namespace Adnc.Infra.Repository.EfCore.Repositories;

/// <summary>
/// Simple, basic EF repository — suitable for DDD development where entities must inherit AggregateRoot.
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public class EfBasicRepository<TEntity>(AdncDbContext dbContext) : AbstractEfRepository<TEntity>(dbContext), IRepository<TEntity>,IEfBasicRepository<TEntity>
        where TEntity : Entity, IEfEntity<long>
{
    public virtual async Task<TEntity?> GetAsync(long keyValue, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, bool writeDb = false, CancellationToken cancellationToken = default)
    {
        var query = GetDbSet(writeDb, false).Where(t => t.Id == keyValue);
        if (navigationPropertyPath is null)
        {
            return await query.FirstOrDefaultAsync(cancellationToken);
        }
        else
        {
            return await query.Include(navigationPropertyPath).FirstOrDefaultAsync(cancellationToken);
        }
    }

    public virtual async Task<TEntity> GetRequiredAsync(long keyValue, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, bool writeDb = false, CancellationToken cancellationToken = default)
    {
        var entity = await GetAsync(keyValue, navigationPropertyPath, writeDb, cancellationToken);
        return entity is null ? throw new InvalidDataException($"The entity with id {keyValue} was not found.") : entity;
    }

    public virtual async Task<TEntity?> GetAsync(long keyValue, IEnumerable<Expression<Func<TEntity, dynamic>>>? navigationPropertyPaths = null, bool writeDb = false, CancellationToken cancellationToken = default)
    {
        var navigationPaths = navigationPropertyPaths?.ToList();
        if (navigationPaths is null)
        {
            return await GetAsync(keyValue, navigationPropertyPath: null, writeDb, cancellationToken);
        }

        if (navigationPaths.Count == 1)
        {
            return await GetAsync(keyValue, navigationPaths[0], writeDb, cancellationToken);
        }

        var query = GetDbSet(writeDb, false).Where(t => t.Id == keyValue);
        foreach (var navigationPath in navigationPaths)
        {
            query = query.Include(navigationPath);
        }
        return await query.FirstOrDefaultAsync(cancellationToken);
    }
}
