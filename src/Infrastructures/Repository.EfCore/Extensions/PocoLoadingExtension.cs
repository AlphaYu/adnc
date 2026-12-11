using System.Runtime.CompilerServices;

namespace Adnc.Infra.Repository.EfCore.Extensions;

/// <summary>
/// Lazy-loading extension methods
/// </summary>
[Obsolete("Use EF Core ILazyLoader for lazy loading.")]
public static class PocoLoadingExtension
{
    [Obsolete("Use EF Core ILazyLoader for lazy loading.")]
    public static TRelated Load<TRelated>(
         this Action<object, string> loader,
         object entity,
         ref TRelated navigationField,
         [CallerMemberName] string? navigationName = null)
         where TRelated : class
    {
        loader?.Invoke(entity, navigationName ?? string.Empty);

        return navigationField;
    }
}
