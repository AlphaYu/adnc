using Microsoft.EntityFrameworkCore.Query;

namespace Adnc.Infra.Repository.EfCore.Repositories;

/// <summary>
/// Default full-featured EF repository implementation
/// </summary>
/// <typeparam name="TEntity"></typeparam>
public class EfRepository<TEntity>(AdncDbContext dbContext, Operater operater, IAdoQuerierRepository? adoQuerier = null) : AbstractEfRepository<TEntity>(dbContext), IRepository<TEntity>,IEfBaseRepository<TEntity>, IEfRepository<TEntity>
  where TEntity : class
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

    public virtual IQueryable<TrdEntity> GetQueryable<TrdEntity>(bool writeDb = false, bool noTracking = true) where TrdEntity : class
        => GetDbSet<TrdEntity>(writeDb, noTracking);

    public virtual async Task<TEntity?> FetchAsync(Expression<Func<TEntity, bool>> whereExpression, Expression<Func<TEntity, dynamic>>? navigationPropertyPath = null, Expression<Func<TEntity, object>>? orderByExpression = null, bool ascending = false, bool writeDb = false, bool noTracking = true, CancellationToken cancellationToken = default)
    {
        TEntity? result;

        var query = GetDbSet(writeDb, noTracking).Where(whereExpression);

        if (navigationPropertyPath is not null)
        {
            query = query.Include(navigationPropertyPath);
        }

        result = orderByExpression is null
            ? await query.FirstOrDefaultAsync(cancellationToken)
            : ascending
                ? await query.OrderBy(orderByExpression).FirstOrDefaultAsync(cancellationToken)
                : await query.OrderByDescending(orderByExpression).FirstOrDefaultAsync(cancellationToken);

        return result;
    }

    public virtual async Task<TResult?> FetchAsync<TResult>(Expression<Func<TEntity, TResult>> selector, Expression<Func<TEntity, bool>> whereExpression, Expression<Func<TEntity, object>>? orderByExpression = null, bool ascending = false, bool writeDb = false, bool noTracking = true, CancellationToken cancellationToken = default)
    {
        TResult? result;

        var query = GetDbSet(writeDb, noTracking).Where(whereExpression);

        result = orderByExpression is null
            ? await query.Select(selector).FirstOrDefaultAsync(cancellationToken)
            : ascending
                ? await query.OrderBy(orderByExpression).Select(selector).FirstOrDefaultAsync(cancellationToken)
                : await query.OrderByDescending(orderByExpression).Select(selector).FirstOrDefaultAsync(cancellationToken);

        return result;
    }

    [Obsolete("Use ExecuteDeleteAsync with an ID predicate instead.")]
    public virtual Task<int> DeleteAsync(long keyValue, CancellationToken cancellationToken = default)
        => ExecuteDeleteAsync(CreateKeyPredicate(keyValue), cancellationToken);

    public virtual async Task<int> ExecuteDeleteAsync(Expression<Func<TEntity, bool>> whereExpression, CancellationToken cancellationToken = default)
    {
        var queryAble = DbContext.Set<TEntity>().Where(whereExpression);
        if (!HasProperty(nameof(ISoftDelete.IsDeleted), typeof(bool)))
        {
            return await queryAble.ExecuteDeleteAsync(cancellationToken);
        }

        var hasModificationAudit = HasPropertyPair(
            nameof(IFullAuditInfo.ModifyBy),
            typeof(long),
            nameof(IFullAuditInfo.ModifyTime),
            typeof(DateTime));
        return await queryAble.ExecuteUpdateAsync(setters =>
        {
            setters.SetProperty(entity => EF.Property<bool>(entity, nameof(ISoftDelete.IsDeleted)), true);
            if (hasModificationAudit)
            {
                setters.SetProperty(entity => EF.Property<long>(entity, nameof(IFullAuditInfo.ModifyBy)), operater.Id);
                setters.SetProperty(entity => EF.Property<DateTime>(entity, nameof(IFullAuditInfo.ModifyTime)), DateTime.Now);
            }
        }, cancellationToken);
    }

    public virtual async Task<int> ExecuteUpdateAsync(Expression<Func<TEntity, bool>> whereExpression, Action<UpdateSettersBuilder<TEntity>> setPropertyCalls, CancellationToken cancellationToken = default)
    {
        var hasModificationAudit = HasPropertyPair(
            nameof(IFullAuditInfo.ModifyBy),
            typeof(long),
            nameof(IFullAuditInfo.ModifyTime),
            typeof(DateTime));

        Action<UpdateSettersBuilder<TEntity>> newSetPropertyCalls = setter =>
        {
            setPropertyCalls(setter);
            if (hasModificationAudit)
            {
                setter.SetProperty(entity => EF.Property<long>(entity, nameof(IFullAuditInfo.ModifyBy)), operater.Id);
                setter.SetProperty(entity => EF.Property<DateTime>(entity, nameof(IFullAuditInfo.ModifyTime)), DateTime.Now);
            }
        };

        return await DbContext.Set<TEntity>().Where(whereExpression).ExecuteUpdateAsync(newSetPropertyCalls, cancellationToken);
    }

    private bool HasProperty(string propertyName, Type propertyType)
    {
        var entityType = DbContext.Model.FindEntityType(typeof(TEntity))
            ?? throw new InvalidOperationException($"Entity type '{typeof(TEntity).FullName}' is not part of the EF model.");
        var property = entityType.FindProperty(propertyName);
        if (property is null)
        {
            return false;
        }

        if (property.ClrType != propertyType)
        {
            throw new InvalidOperationException($"Property '{propertyName}' on '{entityType.DisplayName()}' must be '{propertyType.Name}'.");
        }

        return true;
    }

    private bool HasPropertyPair(string firstProperty, Type firstType, string secondProperty, Type secondType)
    {
        var hasFirst = HasProperty(firstProperty, firstType);
        var hasSecond = HasProperty(secondProperty, secondType);
        if (hasFirst != hasSecond)
        {
            throw new InvalidOperationException($"Entity type '{typeof(TEntity).FullName}' must define both '{firstProperty}' and '{secondProperty}'.");
        }

        return hasFirst;
    }
}
