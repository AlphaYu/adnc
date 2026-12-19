using System.Reflection;
using Adnc.Infra.Repository;
using Adnc.Infra.Repository.EfCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace Adnc.Infra.Repository.EfCore.UnitTests;

public sealed class XmlDocumentationReaderTests
{
    [Fact]
    public void Entity_and_property_comments_are_loaded_from_xml_documentation()
    {
        var modelBuilder = new ModelBuilder(new ConventionSet());
        modelBuilder.Entity<XmlDocumentedEntity>().Property(entity => entity.Name);
        new DocumentedModelConfigurationContributor().OnModelCreating(modelBuilder);

        var entityType = modelBuilder.Model.FindEntityType(typeof(XmlDocumentedEntity));
        Assert.NotNull(entityType);
        Assert.Equal("Documented entity table.", entityType.GetComment());
        Assert.Equal(
            "Documented property comment.",
            entityType.FindProperty(nameof(XmlDocumentedEntity.Name))?.GetComment());
    }

    private sealed class DocumentedModelConfigurationContributor : AbstractModelConfigurationContributor
    {
        protected override Assembly GetEntityAssembly() => typeof(AbstractModelConfigurationContributor).Assembly;

        protected override List<Type> GetEntityTypes(Assembly assembly) => [typeof(XmlDocumentedEntity)];
    }
}

/// <summary>Documented entity table.</summary>
public sealed class XmlDocumentedEntity : Entity
{
    /// <summary>Documented property comment.</summary>
    public string Name { get; set; } = string.Empty;
}
