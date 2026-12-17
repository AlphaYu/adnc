using System.Reflection;
using Adnc.Infra.Repository.EfCore.Internal;

namespace Adnc.Infra.Repository.EfCore;

public abstract class AbstractEntityInfo : IModelConfigurationContributor
{
    public virtual void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder, nameof(modelBuilder));

        var entityAssembly = GetEntityAssembly();
        var configurationAssembly = GetConfigurationAssembly();

        modelBuilder.ApplyConfigurationsFromAssembly(configurationAssembly);
        SetComment(modelBuilder, GetEntityTypes(entityAssembly));
        SetTableName(modelBuilder);
    }

    protected abstract Assembly GetEntityAssembly();

    protected virtual Assembly GetConfigurationAssembly() => GetEntityAssembly();

    protected virtual void SetComment(ModelBuilder modelBuilder, List<Type> entityTypes)
    {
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
    }

    protected virtual void SetTableName(ModelBuilder modelBuilder)
    {
    }

    protected virtual List<Type> GetEntityTypes(Assembly assembly)
    {
        var typeList = assembly.GetTypes().Where(type => !type.IsAbstract && typeof(Entity).IsAssignableFrom(type)).ToList();
        return typeList?.ToList() ?? new List<Type>();
    }
}
