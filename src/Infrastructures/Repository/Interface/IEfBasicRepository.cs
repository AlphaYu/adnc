namespace Adnc.Infra.Repository;

/// <summary>
/// Simple, basic EF repository interface.
/// Suitable for DDD development; entity must inherit AggregateRoot.
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public interface IEfBasicRepository<TEntity> : IEfBaseRepository<TEntity>
           where TEntity : Entity, IEfEntity<long>
{
    /// <summary>
    /// Physically removes an entity and saves all pending changes in the context.
    /// </summary>
    /// <remarks>
    /// An entity implementing ISoftDelete is also physically deleted. EF Core tracking,
    /// cascade behavior and configured concurrency checks apply.
    /// </remarks>
    Task<int> RemoveAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Physically removes entities and saves all pending changes in the context.
    /// </summary>
    /// <remarks>
    /// Entities implementing ISoftDelete are also physically deleted. EF Core tracking,
    /// cascade behavior and configured concurrency checks apply.
    /// </remarks>
    Task<int> RemoveRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);

    Task<TEntity?> GetAsync(long keyValue, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, bool writeDb = false, CancellationToken cancellationToken = default);

    Task<TEntity> GetRequiredAsync(long keyValue, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, bool writeDb = false, CancellationToken cancellationToken = default);
}
