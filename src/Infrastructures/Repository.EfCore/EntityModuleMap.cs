using System.Collections.Concurrent;

namespace Adnc.Infra.Repository.EfCore;

public static class EntityModuleMap
{
    public static string CurrentModule { get; set; } = string.Empty;

    private static readonly ConcurrentDictionary<Type, string> _entityModuleMap = [];
    public static void Add(Type entityType, string moduleName)
    {
        ArgumentNullException.ThrowIfNull(entityType, nameof(entityType));
        ArgumentException.ThrowIfNullOrEmpty(moduleName, nameof(moduleName));

        _entityModuleMap[entityType] = moduleName;
    }

    public static void AddRange(IEnumerable<Type> entityTypes, string moduleName)
    {
        foreach (var entityType in entityTypes)
        {
            _entityModuleMap[entityType] = moduleName;
        }
    }

    public static string Get(Type entityType)
    {
        ArgumentNullException.ThrowIfNull(entityType, nameof(entityType));

        if (_entityModuleMap.TryGetValue(entityType, out var name))
        {
            return name;
        }
        throw new KeyNotFoundException($"Module name not found for entity type: {entityType.FullName}. Please ensure it is registered via Add().");
    }
}
