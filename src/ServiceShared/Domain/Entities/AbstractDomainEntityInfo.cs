namespace Adnc.Shared.Domain.Entities;

public abstract class AbstractDomainEntityInfo : AbstractEntityInfo, IEntityInfo
{
    protected override List<Type> GetEntityTypes(Assembly assembly)
    {
        var typeList = assembly.GetTypes()
                                .Where(m => m.FullName != null
                                         && (typeof(AggregateRoot).IsAssignableFrom(m) || typeof(DomainEntity).IsAssignableFrom(m) || typeof(EfEntity).IsAssignableFrom(m))
                                         && !m.IsAbstract)
                                .ToList();
        return typeList;
    }
}
