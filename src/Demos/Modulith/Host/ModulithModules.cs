using Adnc.Shared.Application.Modulith;

namespace Adnc.Modulith.Host;

internal static class ModulithModules
{
    public static IReadOnlyList<IModulithModule> All { get; } =
    [
        new global::Adnc.Modulith.Customer.Application.CustomerModule(),
        new global::Adnc.Modulith.Catalog.Application.CatalogModule(),
        new global::Adnc.Modulith.Ordering.Application.OrderingModule()
    ];
}
