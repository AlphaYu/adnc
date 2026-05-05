using System.Collections.Concurrent;

namespace Adnc.Infra.Repository.EfCore;

public static class EntityModuleMap
{
    private static readonly ConcurrentDictionary<Type, string> _entityModuleMap = [];
    private static readonly ConcurrentDictionary<string, byte> _moduleNames = [];
    public static void Add(Type entityType, string moduleName)
    {
        ArgumentNullException.ThrowIfNull(entityType, nameof(entityType));
        ArgumentException.ThrowIfNullOrEmpty(moduleName, nameof(moduleName));

        _entityModuleMap[entityType] = moduleName;
        _moduleNames[moduleName] = 1;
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

    public static IReadOnlyList<string> GetModules()
        => [.. _moduleNames.Keys];
}
