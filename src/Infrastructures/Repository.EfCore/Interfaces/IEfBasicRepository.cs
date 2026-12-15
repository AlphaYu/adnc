using Adnc.Infra.Repository;

namespace Adnc.Infra.Repository.EfCore;

/// <summary>
/// Simple, basic EF repository interface.
/// Suitable for DDD development; entity must inherit AggregateRoot.
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public interface IEfBasicRepository<TEntity> : IEfBaseRepository<TEntity>
           where TEntity : Entity, IEfEntity<long>
{
    Task<TEntity?> GetAsync(long keyValue, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, bool writeDb = false, CancellationToken cancellationToken = default);

    Task<TEntity> GetRequiredAsync(long keyValue, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, bool writeDb = false, CancellationToken cancellationToken = default);
}
