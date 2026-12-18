using Adnc.Shared.Application.Modulith;

namespace Adnc.Modulith.Catalog.Application;

internal sealed class CatalogModule : IModulithModule
{
    public string Name => nameof(Catalog);

    public void AddApplication(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped)
        => new AppRegistrar(services, serviceInfo, configuration, lifetime).AddApplication();
}
