using Adnc.Shared.Application.Modulith;

namespace Adnc.Modulith.Customer.Application;

public sealed class CustomerModule : IModulithModule
{
    public string Name => nameof(Customer);

    public void AddApplication(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped)
        => new AppRegistrar(services, serviceInfo, configuration, lifetime).AddApplication();
}
