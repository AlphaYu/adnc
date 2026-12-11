using Microsoft.EntityFrameworkCore.Query;

namespace Adnc.Infra.Repository;

/// <summary>
/// The default full-featured EF repository interface.
/// Suitable for traditional 3-tier architecture; entity must inherit EfEntity.
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public interface IEfRepository<TEntity> : IEfBaseRepository<TEntity>
   where TEntity : EfEntity
{
    /// <summary>
    /// Executes a raw SQL query.
    /// </summary>
    IAdoQuerierRepository AdoQuerier { get; }

    /// <summary>
    /// The current transaction.
    /// </summary>
    IDbTransaction? CurrentDbTransaction { get; }

    /// <summary>
    /// Executes a raw SQL write operation.
    /// </summary>
    Task<int> ExecuteSqlInterpolatedAsync(FormattableString sql, CancellationToken cancellationToken = default);

    /// <summary>
    /// Executes a raw SQL write operation.
    /// </summary>
    Task<int> ExecuteSqlRawAsync(string sql, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns IQueryable{TEntity}.
    /// </summary>
    /// <param name="writeDb">Whether to use the read-write database; default false (optional)</param>
    /// <param name="noTracking">Whether to disable tracking; default false (optional)</param>
    /// <returns></returns>
    IQueryable<TEntity> GetAll(bool writeDb = false, bool noTracking = true);

    IQueryable<TrdEntity> GetAll<TrdEntity>(bool writeDb = false, bool noTracking = true) where TrdEntity : EfEntity;

    /// <summary>
    /// Queries by condition and returns a single entity.
    /// </summary>
    /// <param name="whereExpression">Query condition</param>
    /// <param name="navigationPropertyPath">Navigation property (optional)</param>
    /// <param name="orderByExpression">Sort field; default primary key (optional)</param>
    /// <param name="ascending">Sort direction; default descending (optional)</param>
    /// <param name="writeDb">Whether to use the read-write database; default false (optional)</param>
    /// <param name="noTracking">Whether to disable tracking; default true (optional)</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns></returns>
    Task<TEntity?> FetchAsync(Expression<Func<TEntity, bool>> whereExpression, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, Expression<Func<TEntity, object>>? orderByExpression = null, bool ascending = false, bool writeDb = false, bool noTracking = true, CancellationToken cancellationToken = default);

    /// <summary>
    /// Queries by condition and returns a single entity or object.
    /// </summary>
    /// <typeparam name="TResult">Anonymous object type</typeparam>
    /// <param name="selector">Selector</param>
    /// <param name="whereExpression">Query condition</param>
    /// <param name="orderByExpression">Sort field; default primary key (optional)</param>
    /// <param name="ascending">Sort direction; default descending (optional)</param>
    /// <param name="writeDb">Whether to use the read-write database; default false (optional)</param>
    /// <param name="noTracking">Whether to disable tracking; default true (optional)</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns></returns>
    Task<TResult?> FetchAsync<TResult>(Expression<Func<TEntity, TResult>> selector, Expression<Func<TEntity, bool>> whereExpression, Expression<Func<TEntity, object>>? orderByExpression = null, bool ascending = false, bool writeDb = false, bool noTracking = true, CancellationToken cancellationToken = default);

    /// <summary>
    /// Batch update.
    /// </summary>
    /// <remarks>
    /// Executes immediately without SaveChanges and does not synchronize tracked entities.
    /// A later SaveChanges may overwrite these updates when tracked properties are modified,
    /// or raise a concurrency exception if a configured concurrency token no longer matches.
    /// Avoid mixing bulk and tracked operations on the same data. Reload affected entities only
    /// after handling their pending changes; clearing the change tracker discards all pending changes.
    /// Use an explicit transaction when multiple operations must be atomic.
    /// The repository also updates modification audit fields for fully audited entities.
    /// </remarks>
    /// <param name="whereExpression">Query condition</param>
    /// <param name="setPropertyCalls">Fields to update</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns></returns>
    Task<int> ExecuteUpdateAsync(Expression<Func<TEntity, bool>> whereExpression, Action<UpdateSettersBuilder<TEntity>> setPropertyCalls, CancellationToken cancellationToken = default);

    /// <summary>
    /// Batch update.
    /// </summary>
    /// <param name="propertyNameAndValues">Fields and their values to update</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns></returns>
    Task<int> UpdateRangeAsync(Dictionary<long, List<(string propertyName, dynamic propertyValue)>> propertyNameAndValues, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes an entity by ID using <see cref="ExecuteDeleteAsync"/>.
    /// </summary>
    /// <remarks>
    /// Executes immediately, honors query filters, and does not save or synchronize tracked changes.
    /// Soft-deletable entities are marked deleted; other entities are physically deleted.
    /// Concurrency tokens are not checked automatically.
    /// </remarks>
    /// <param name="keyValue">Id</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns>The number of affected rows, or zero when no row matches.</returns>
    [Obsolete("Use ExecuteDeleteAsync with an ID predicate instead.")]
    Task<int> DeleteAsync(long keyValue, CancellationToken cancellationToken = default);

    /// <summary>
    /// Batch delete entities.
    /// </summary>
    /// <remarks>
    /// Executes immediately without SaveChanges and does not synchronize tracked entities.
    /// Entities implementing ISoftDelete are marked deleted; other entities are physically deleted.
    /// Tracked entities retain their prior values and state, and a later save may conflict with the
    /// bulk operation. Avoid mixing bulk and tracked operations on the same data. Handle pending
    /// changes before reloading or clearing the tracker; clearing discards all pending changes.
    /// Queries for soft-deleted entities may require ignoring query filters. Use an explicit
    /// transaction when multiple operations must be atomic.
    /// </remarks>
    /// <param name="whereExpression">Query condition</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/></param>
    /// <returns></returns>
    Task<int> ExecuteDeleteAsync(Expression<Func<TEntity, bool>> whereExpression, CancellationToken cancellationToken = default);
}
