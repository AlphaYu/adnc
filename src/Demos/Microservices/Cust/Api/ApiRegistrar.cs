using Adnc.Demo.Remote.Grpc.Services;
using Adnc.Demo.Remote.Http;
using Adnc.Demo.Remote.Http.Services;

namespace Adnc.Demo.Cust.Api;

public sealed class ApiLayerRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration) : AbstractWebApiRegistrar(services, serviceInfo, configuration)
{
    private readonly IServiceCollection _services = services;
    private readonly IServiceInfo _serviceInfo = serviceInfo;
    private readonly IConfiguration _configuration = configuration;

    public override void AddAdnc()
    {
        var registrar = new AppLayerRegistrar(_services, _serviceInfo, _configuration);
        registrar.AddApplication();

        AddWebApiDefault();

        var mysqlSection = _configuration.GetRequiredSection(NodeConsts.Mysql);
        var redisSecton = _configuration.GetRequiredSection(NodeConsts.Redis);
        var rabbitSecton = _configuration.GetRequiredSection(NodeConsts.RabbitMq);
        var clientProvidedName = _serviceInfo.Id;
        _services.AddHealthChecks(checksBuilder =>
        {
            checksBuilder
                    .AddMySql(mysqlSection)
                    .AddRedis(redisSecton)
                    .AddRabbitMQ(rabbitSecton, clientProvidedName);
        });

        var capPath = $"/{_serviceInfo.RelativeRootPath}/cap";
        var capPolicy = AuthorizePolicy.Default;
        _services.AddCapDashboardStandalone(options =>
        {
            options.PathMatch = capPath;
            options.AllowAnonymousExplicit = false;
            options.AuthorizationPolicy = capPolicy;
        });

        //register others services
        //_services.AddScoped<xxxx>
    }
}

public sealed class AppLayerRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    : AbstractAppRegistrar(services, serviceInfo, configuration, lifetime)
{
    //private readonly IServiceCollection _services = services;
    //private readonly IServiceInfo _serviceInfo = serviceInfo;
    //private readonly IConfiguration _configuration = configuration;
    private readonly Assembly _assembly = Assembly.GetExecutingAssembly();
    protected override Assembly ApplicationLayerAssembly => _assembly;
    protected override Assembly RepositoryOrDomainLayerAssembly => _assembly;

    public override void AddApplication()
    {
        //register default services
        AddApplicaitonDefault();
        //register http services
        var restPolicies = this.GenerateDefaultRefitPolicies();
        AddRestClient<IAdminRestClient>(ServiceAddressConsts.AdminDemoService, restPolicies);
        //register grpc services
        var gprcPolicies = this.GenerateDefaultGrpcPolicies();
        AddGrpcClient<AdminGrpc.AdminGrpcClient>(ServiceAddressConsts.AdminDemoService, gprcPolicies);
        //register event service
        AddCapEventBus(DbTypes.MYSQL, [typeof(CustomerRechargedEventSubscriber), typeof(OrderPaidEventSubscriber)]);
    }
}
