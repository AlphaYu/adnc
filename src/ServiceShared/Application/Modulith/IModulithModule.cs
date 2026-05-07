namespace Adnc.Shared.Application.Modulith;

public interface IModulithModule
{
    string Name { get; }

    void AddApplication(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped);
}
