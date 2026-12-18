using Adnc.Shared.Application.Modulith;

namespace Adnc.Modulith.Ordering.Application;

internal sealed class OrderingModule : IModulithModule
{
    public string Name => nameof(Ordering);

    public void AddApplication(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped)
        => new AppRegistrar(services, serviceInfo, configuration, lifetime).AddApplication();
}
