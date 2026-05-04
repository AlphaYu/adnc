using Microsoft.Extensions.Configuration;

namespace Adnc.Demo.Maint.Application;

public sealed class AppRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    : AbstractAppRegistrar(services, serviceInfo, configuration, lifetime)
{
    //private readonly IServiceCollection _services = services;
    //private readonly IServiceInfo _serviceInfo = serviceInfo;
    //private readonly IConfiguration _configuration = configuration;

    protected override Assembly ApplicationLayerAssembly => Assembly.GetExecutingAssembly();

    protected override Assembly RepositoryOrDomainLayerAssembly => typeof(EntityInfo).Assembly;

    public override void AddApplication()
    {
        AddApplicaitonDefault();
        //var rabbitSecton = _configuration.GetRequiredSection(NodeConsts.RabbitMq);
        //_services.AddRabbitMqModule(ApplicationLayerAssembly, rabbitSecton, "client name");
    }
}
