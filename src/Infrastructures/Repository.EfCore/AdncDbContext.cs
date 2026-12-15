namespace Adnc.Infra.Repository.EfCore;

public class AdncDbContext : DbContext
{
    private readonly IEnumerable<IModelConfigurationContributor> _entityInfos;
    private readonly Operater _operater;

    public AdncDbContext(DbContextOptions options, IModelConfigurationContributor entityInfo, Operater operater)
        : this(options, new[] { entityInfo }, operater)
    {
    }

    public AdncDbContext(DbContextOptions options, IEnumerable<IModelConfigurationContributor> entityInfos, Operater operater)
        : base(options)
    {
        _entityInfos = entityInfos ?? throw new ArgumentNullException(nameof(entityInfos));
        _operater = operater ?? throw new ArgumentNullException(nameof(operater));
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        SetSoftDeleteStates();
        SetAuditFields();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        SetSoftDeleteStates();
        SetAuditFields();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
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

    protected virtual void SetSoftDeleteStates()
    {
        var deletedSoftDeleteEntities = ChangeTracker
            .Entries<ISoftDelete>()
            .Where(x => x.State == EntityState.Deleted);

        deletedSoftDeleteEntities.ForEach(entry =>
        {
            entry.Entity.IsDeleted = true;
            entry.State = EntityState.Modified;
        });
    }
}
