using System.Reflection;
using Adnc.Infra.Repository.EfCore.Internal;

namespace Adnc.Infra.Repository.EfCore;

public abstract class AbstractEntityInfo : IModelConfigurationContributor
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
            var tableComment = XmlDocumentationReader.GetSummary(metadata.ClrType);
            entityTypeBuilder.ToTable(t => t.HasComment(tableComment));

            var properties = metadata.GetProperties();
            properties.ForEach(property =>
             {
                 var propertyName = property.Name;
                 var memberComment = XmlDocumentationReader.GetSummary(
                     metadata.ClrType?.GetMember(propertyName)?.FirstOrDefault());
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
                                                 && typeof(Entity).IsAssignableFrom(m)
                                                 && !m.IsAbstract);

        return typeList?.ToList() ?? [];
    }
}
