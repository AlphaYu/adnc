namespace Adnc.Demo.Admin.Application;

public sealed class AppRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    : AbstractAppRegistrar(services, serviceInfo, configuration, lifetime)
{
    //private readonly IServiceCollection _services = services;
    //private readonly IServiceInfo _serviceInfo = serviceInfo;
    //private readonly IConfiguration _configuration = configuration;

    protected override Assembly ApplicationLayerAssembly => Assembly.GetExecutingAssembly();

    protected override Assembly RepositoryLayerAssembly => typeof(ModelConfigurationContributor).Assembly;

    public override void AddApplication()
    {
        AddApplicaitonDefault();
        //add other serviceProvider
        //_services.Addxxxxx();
    }
}
