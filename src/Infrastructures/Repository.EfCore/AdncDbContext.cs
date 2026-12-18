namespace Adnc.Infra.Repository.EfCore;

public class AdncDbContext : DbContext
{
    private readonly IEnumerable<IModelConfigurationContributor> _modelConfigurationContributors;
    private readonly Operater _operater;

    public AdncDbContext(DbContextOptions options, IModelConfigurationContributor modelConfigurationContributor, Operater operater)
        : this(options, new[] { modelConfigurationContributor }, operater)
    {
    }

    public AdncDbContext(DbContextOptions options, IEnumerable<IModelConfigurationContributor> modelConfigurationContributors, Operater operater)
        : base(options)
    {
        _modelConfigurationContributors = modelConfigurationContributors ?? throw new ArgumentNullException(nameof(modelConfigurationContributors));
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
        foreach (var modelConfigurationContributor in _modelConfigurationContributors)
        {
            modelConfigurationContributor.OnModelCreating(modelBuilder);
        }
    }

    protected virtual void SetAuditFields()
    {
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.State == EntityState.Added
                && HasPropertyPair(entry, nameof(IBasicAuditInfo.CreateBy), typeof(long), nameof(IBasicAuditInfo.CreateTime), typeof(DateTime)))
            {
                entry.Property(nameof(IBasicAuditInfo.CreateBy)).CurrentValue = _operater.Id;
                entry.Property(nameof(IBasicAuditInfo.CreateTime)).CurrentValue = DateTime.Now;
            }

            if ((entry.State == EntityState.Modified || entry.State == EntityState.Added)
                && HasPropertyPair(entry, nameof(IFullAuditInfo.ModifyBy), typeof(long), nameof(IFullAuditInfo.ModifyTime), typeof(DateTime)))
            {
                entry.Property(nameof(IFullAuditInfo.ModifyBy)).CurrentValue = _operater.Id;
                entry.Property(nameof(IFullAuditInfo.ModifyTime)).CurrentValue = DateTime.Now;
            }
        }
    }

    protected virtual void SetSoftDeleteStates()
    {
        foreach (var entry in ChangeTracker.Entries().Where(x => x.State == EntityState.Deleted).ToArray())
        {
            var property = entry.Metadata.FindProperty(nameof(ISoftDelete.IsDeleted));
            if (property is null)
            {
                continue;
            }

            EnsurePropertyType(entry, property.Name, typeof(bool));
            entry.CurrentValues.SetValues(entry.OriginalValues);
            entry.State = EntityState.Unchanged;

            var isDeletedProperty = entry.Property(property.Name);
            isDeletedProperty.CurrentValue = true;
            isDeletedProperty.IsModified = true;
        }
    }

    private static bool HasPropertyPair(EntityEntry entry, string firstProperty, Type firstType, string secondProperty, Type secondType)
    {
        var hasFirst = entry.Metadata.FindProperty(firstProperty) is not null;
        var hasSecond = entry.Metadata.FindProperty(secondProperty) is not null;
        if (hasFirst != hasSecond)
        {
            throw new InvalidOperationException($"Entity type '{entry.Metadata.DisplayName()}' must define both '{firstProperty}' and '{secondProperty}'.");
        }

        if (!hasFirst)
        {
            return false;
        }

        EnsurePropertyType(entry, firstProperty, firstType);
        EnsurePropertyType(entry, secondProperty, secondType);
        return true;
    }

    private static void EnsurePropertyType(EntityEntry entry, string propertyName, Type expectedType)
    {
        var property = entry.Metadata.FindProperty(propertyName)
            ?? throw new InvalidOperationException($"Entity type '{entry.Metadata.DisplayName()}' does not define '{propertyName}'.");
        if (property.ClrType != expectedType)
        {
            throw new InvalidOperationException($"Property '{propertyName}' on '{entry.Metadata.DisplayName()}' must be '{expectedType.Name}'.");
        }
    }
}
