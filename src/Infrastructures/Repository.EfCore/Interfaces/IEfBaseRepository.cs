namespace Adnc.Infra.Repository;

/// <summary>
/// Base interface for EF repositories
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public interface IEfBaseRepository<TEntity> : IRepository<TEntity>
           where TEntity : class
{
    /// <summary>
    /// Inserts a single entity.
    /// </summary>
    /// <remarks>
    /// Calls SaveChangesAsync on the shared context, saving all pending changes, not only this entity.
    /// An existing explicit transaction is not committed by this method.
    /// </remarks>
    /// <param name="entity"><see cref="T:TEntity"/></param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns>The SaveChangesAsync result for the entire context, not just this entity.</returns>
    Task<int> InsertAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Inserts a batch of entities.
    /// </summary>
    /// <remarks>
    /// Calls SaveChangesAsync on the shared context, saving all pending changes even when the collection is empty.
    /// An existing explicit transaction is not committed by this method.
    /// </remarks>
    /// <param name="entities"><see cref="T:TEntity"/></param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns>The SaveChangesAsync result for the entire context, not just these entities.</returns>
    Task<int> InsertRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a single entity.
    /// </summary>
    /// <remarks>
    /// The entity must be tracked and cannot be Added or Deleted. Calls SaveChangesAsync on the shared
    /// context, saving all pending changes even if the entity is unchanged. An existing explicit transaction
    /// is not committed by this method.
    /// </remarks>
    /// <param name="entity"><see cref="T:TEntity"/></param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns>The SaveChangesAsync result for the entire context, not just this entity.</returns>
    Task<int> UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates a batch of entities.
    /// </summary>
    /// <remarks>
    /// Each entity must be tracked and cannot be Added or Deleted. After validation, calls SaveChangesAsync
    /// on the shared context, saving all pending changes even when the collection is empty. An existing
    /// explicit transaction is not committed by this method.
    /// </remarks>
    /// <param name="entities">Tracked entities to update.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns>The SaveChangesAsync result for the entire context, not just these entities.</returns>
    Task<int> UpdateRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an entity and saves all pending changes in the context.
    /// </summary>
    /// <remarks>
    /// Soft-deletable entities must be tracked before deletion. Their pending changes to other properties are discarded;
    /// only the soft-delete and modification-audit fields are updated. Other entities are physically deleted and may be untracked.
    /// An existing explicit transaction is not committed by this method.
    /// </remarks>
    Task<int> DeleteAsync(TEntity entity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes entities and saves all pending changes in the context.
    /// </summary>
    /// <remarks>
    /// All soft-deletable entities must be tracked before deletion. Their pending changes to other properties are discarded;
    /// only the soft-delete and modification-audit fields are updated. Other entities are physically deleted and may be untracked.
    /// An existing explicit transaction is not committed by this method.
    /// </remarks>
    Task<int> DeleteRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether any entity matches the given condition.
    /// </summary>
    /// <param name="whereExpression">Query condition</param>
    /// <param name="writeDb">Whether to use the read-write database; default false (optional)</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns></returns>
    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> whereExpression, bool writeDb = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts entities matching the given condition.
    /// </summary>
    /// <param name="whereExpression">Query condition</param>
    /// <param name="writeDb">Whether to use the read-write database; default false (optional)</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns></returns>
    Task<int> CountAsync(Expression<Func<TEntity, bool>> whereExpression, bool writeDb = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the queryable source for the entity.
    /// </summary>
    /// <param name="writeDb">Whether to use the read-write database; default false (optional)</param>
    /// <param name="noTracking">Whether to disable tracking; default false (optional)</param>
    /// <returns></returns>
    IQueryable<TEntity> GetQueryable(bool writeDb = false, bool noTracking = true);
}
