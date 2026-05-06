namespace Adnc.Modulith.Host;

public sealed class ApiRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration) : AbstractWebApiRegistrar(services, serviceInfo, configuration)
{
    private readonly IServiceCollection _services = services;
    private readonly IServiceInfo _serviceInfo = serviceInfo;
    private readonly IConfiguration _configuration = configuration;

    public override void AddAdnc()
    {
        new global::Adnc.Modulith.Customer.Application.AppRegistrar(_services, _serviceInfo, _configuration).AddApplication();
        new global::Adnc.Modulith.Catalog.Application.AppRegistrar(_services, _serviceInfo, _configuration).AddApplication();
        new global::Adnc.Modulith.Ordering.Application.AppRegistrar(_services, _serviceInfo, _configuration).AddApplication();

        AddWebApiDefault();
        _services.AddHealthChecks();
    }
}
