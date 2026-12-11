using Microsoft.EntityFrameworkCore.Query;

namespace Adnc.Infra.Repository.EfCore.Repositories;

/// <summary>
/// Default full-featured EF repository implementation
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public class EfRepository<TEntity>(AdncDbContext dbContext, Operater operater, IAdoQuerierRepository? adoQuerier = null) : AbstractEfBaseRepository<TEntity>(dbContext), IEfRepository<TEntity>
  where TEntity : EfEntity, new()
{
    private readonly IAdoQuerierRepository? _adoQuerier = adoQuerier;

    public IAdoQuerierRepository AdoQuerier
    {
        get
        {
            if (_adoQuerier is null)
            {
                throw new ArgumentNullException(nameof(_adoQuerier));
            }

            if (!_adoQuerier.HasDbConnection())
            {
                _adoQuerier.ChangeOrSetDbConnection(DbContext.Database.GetDbConnection());
            }

            return _adoQuerier;
        }
    }

    public async Task<int> ExecuteSqlInterpolatedAsync(FormattableString sql, CancellationToken cancellationToken = default)
       => await DbContext.Database.ExecuteSqlInterpolatedAsync(sql, cancellationToken);

    public async Task<int> ExecuteSqlRawAsync(string sql, CancellationToken cancellationToken = default)
       => await DbContext.Database.ExecuteSqlRawAsync(sql, cancellationToken);

    public IDbTransaction? CurrentDbTransaction => DbContext.Database.CurrentTransaction?.GetDbTransaction();

    public virtual IQueryable<TEntity> GetAll(bool writeDb = false, bool noTracking = true)
        => GetDbSet(writeDb, noTracking);

    public virtual IQueryable<TrdEntity> GetAll<TrdEntity>(bool writeDb = false, bool noTracking = true) where TrdEntity : EfEntity
        => GetDbSet<TrdEntity>(writeDb, noTracking);

    public virtual async Task<TEntity?> FetchAsync(Expression<Func<TEntity, bool>> whereExpression, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, Expression<Func<TEntity, object>>? orderByExpression = null, bool ascending = false, bool writeDb = false, bool noTracking = true, CancellationToken cancellationToken = default)
    {
        TEntity? result;

        var query = GetDbSet(writeDb, noTracking).Where(whereExpression);

        if (navigationPropertyPath is not null)
        {
            query = query.Include(navigationPropertyPath);
        }

        if (orderByExpression is null)
        {
            result = await query.OrderByDescending(x => x.Id).FirstOrDefaultAsync(cancellationToken);
        }
        else
        {
            result = ascending
                      ? await query.OrderBy(orderByExpression).FirstOrDefaultAsync(cancellationToken)
                      : await query.OrderByDescending(orderByExpression).FirstOrDefaultAsync(cancellationToken)
                      ;
        }

        return result;
    }

    public virtual async Task<TResult?> FetchAsync<TResult>(Expression<Func<TEntity, TResult>> selector, Expression<Func<TEntity, bool>> whereExpression, Expression<Func<TEntity, object>>? orderByExpression = null, bool ascending = false, bool writeDb = false, bool noTracking = true, CancellationToken cancellationToken = default)
    {
        TResult? result;

        var query = GetDbSet(writeDb, noTracking).Where(whereExpression);

        if (orderByExpression is null)
        {
            result = await query.OrderByDescending(x => x.Id).Select(selector).FirstOrDefaultAsync(cancellationToken);
        }
        else
        {
            result = ascending
                      ? await query.OrderBy(orderByExpression).Select(selector).FirstOrDefaultAsync(cancellationToken)
                      : await query.OrderByDescending(orderByExpression).Select(selector).FirstOrDefaultAsync(cancellationToken)
                      ;
        }

        return result;
    }

    [Obsolete("Use ExecuteDeleteAsync with an ID predicate instead.")]
    public virtual Task<int> DeleteAsync(long keyValue, CancellationToken cancellationToken = default)
        => ExecuteDeleteAsync(entity => entity.Id == keyValue, cancellationToken);

    public virtual async Task<int> ExecuteDeleteAsync(Expression<Func<TEntity, bool>> whereExpression, CancellationToken cancellationToken = default)
    {
        var queryAble = DbContext.Set<TEntity>().Where(whereExpression);
        var enityType = typeof(TEntity);
        var hasSoftDeleteMember = typeof(ISoftDelete).IsAssignableFrom(enityType);
        if (!hasSoftDeleteMember)
        {
            return await queryAble.ExecuteDeleteAsync(cancellationToken);
        }
        else
        {
            var hasfullAuditInfoMember = typeof(IFullAuditInfo).IsAssignableFrom(enityType);
            if (!hasfullAuditInfoMember)
            {
                return await queryAble.ExecuteUpdateAsync(setters => setters.SetProperty(setter => ((ISoftDelete)setter).IsDeleted, true), cancellationToken);
            }
            else
            {
                return await queryAble.ExecuteUpdateAsync(setters => setters
                .SetProperty(setter => ((ISoftDelete)setter).IsDeleted, true)
                .SetProperty(setter => ((IFullAuditInfo)setter).ModifyBy, operater.Id)
                .SetProperty(setter => ((IFullAuditInfo)setter).ModifyTime, DateTime.Now), cancellationToken);
            }
        }
    }

    public virtual async Task<int> ExecuteUpdateAsync(Expression<Func<TEntity, bool>> whereExpression, Action<UpdateSettersBuilder<TEntity>> setPropertyCalls, CancellationToken cancellationToken = default)
    {
        var enityType = typeof(TEntity);
        var hasfullAuditInfoMember = typeof(IFullAuditInfo).IsAssignableFrom(enityType);

        Action<UpdateSettersBuilder<TEntity>> newSetPropertyCalls = setter =>
        {
            setPropertyCalls(setter);
            if (hasfullAuditInfoMember)
            {
                setter.SetProperty(entity => ((IFullAuditInfo)entity).ModifyBy, operater.Id);
                setter.SetProperty(entity => ((IFullAuditInfo)entity).ModifyTime, DateTime.Now);
            }
        };

        return await DbContext.Set<TEntity>().Where(whereExpression).ExecuteUpdateAsync(newSetPropertyCalls, cancellationToken);
    }
}
