using Microsoft.Extensions.DependencyInjection;

namespace Adnc.Infra.Repository.EfCore;

public class AdncDbContext : DbContext
{
    private readonly IEnumerable<IEntityInfo> _entityInfos;
    private readonly Operater _operater;

    public AdncDbContext(DbContextOptions options, IEntityInfo entityInfo, Operater operater)
        : this(options, [entityInfo], operater)
    {
    }

    [ActivatorUtilitiesConstructor]
    public AdncDbContext(DbContextOptions options, IEnumerable<IEntityInfo> entityInfos, Operater operater)
        : base(options)
    {
        _entityInfos = entityInfos ?? throw new ArgumentNullException(nameof(entityInfos));
        _operater = operater ?? throw new ArgumentNullException(nameof(operater));
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        //efcore7 support this feature , default is WhenNeeded
        //Database.AutoTransactionBehavior = AutoTransactionBehavior.WhenNeeded;
        SetAuditFields();
        var result = base.SaveChangesAsync(cancellationToken);
        return result;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var entityInfo in _entityInfos)
        {
            entityInfo.OnModelCreating(modelBuilder);
        }
    }

    protected virtual void SetAuditFields()
    {
        var allBasicAuditEntities = ChangeTracker.Entries<IBasicAuditInfo>().Where(x => x.State == EntityState.Added);
        allBasicAuditEntities.ForEach(entry =>
        {
            entry.Entity.CreateBy = _operater.Id;
            entry.Entity.CreateTime = DateTime.Now;
        });

        var auditFullEntities = ChangeTracker.Entries<IFullAuditInfo>().Where(x => x.State == EntityState.Modified || x.State == EntityState.Added);
        auditFullEntities.ForEach(entry =>
        {
            entry.Entity.ModifyBy = _operater.Id;
            entry.Entity.ModifyTime = DateTime.Now;
        });
    }
}
