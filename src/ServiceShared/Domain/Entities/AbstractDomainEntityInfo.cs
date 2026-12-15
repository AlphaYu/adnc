using Microsoft.EntityFrameworkCore;

namespace Adnc.Shared.Domain.Entities;

public abstract class AbstractDomainEntityInfo : IModelConfigurationContributor
{
    public virtual void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder, nameof(modelBuilder));

        var assembly = GetEntityAssembly();
        modelBuilder.ApplyConfigurationsFromAssembly(assembly);

        var entityTypes = GetEntityTypes(assembly);
        entityTypes.ForEach(entityType => modelBuilder.Entity(entityType, entityTypeBuilder =>
        {
            var metadata = entityTypeBuilder.Metadata;
            var tableComment = metadata.ClrType.GetSummary();
            entityTypeBuilder.ToTable(t => t.HasComment(tableComment));

            var properties = metadata.GetProperties();
            properties.ForEach(property =>
            {
                var propertyName = property.Name;
                var memberComment = metadata.ClrType?.GetMember(propertyName)?.FirstOrDefault()?.GetSummary();
                entityTypeBuilder.Property(propertyName).HasComment(memberComment);
            });
        }));

        SetTableName(modelBuilder);
    }

    protected abstract Assembly GetEntityAssembly();

    protected virtual void SetTableName(ModelBuilder modelBuilder)
    {
    }

    protected virtual List<Type> GetEntityTypes(Assembly assembly)
    {
        var typeList = assembly.GetTypes()
                                .Where(m => m.FullName != null
                                         && (typeof(AggregateRoot).IsAssignableFrom(m) || typeof(DomainEntity).IsAssignableFrom(m) || typeof(EfEntity).IsAssignableFrom(m))
                                         && !m.IsAbstract)
                                .ToList();
        return typeList;
    }
}
