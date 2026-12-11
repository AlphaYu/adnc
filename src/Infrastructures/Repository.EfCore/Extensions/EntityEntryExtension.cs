using Microsoft.EntityFrameworkCore.Metadata;

namespace Microsoft.EntityFrameworkCore.ChangeTracking;

public static class EntityEntryExtension
{
    public static string? GetColumnName(this PropertyEntry entry)
    {
        var storeObjectId = StoreObjectIdentifier.Create(entry.Metadata.DeclaringType, StoreObjectType.Table);
        return entry.Metadata.GetColumnName(storeObjectId.GetValueOrDefault());
    }
}
