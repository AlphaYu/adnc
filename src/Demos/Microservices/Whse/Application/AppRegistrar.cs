using Adnc.Demo.Remote.Http;
using Adnc.Demo.Whse.Domain.Repositories;
using Adnc.Demo.Whse.Repository;
using Adnc.Demo.Whse.Repository.Repositories;
using Adnc.Shared;
using Adnc.Shared.Application.Extensions;
using Adnc.Shared.Application.Registrar;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Adnc.Demo.Whse.Application;

public sealed class AppRegistrar : AbstractAppRegistrar
{
    private readonly IServiceCollection _services;
    private readonly IConfiguration _configuration;
    private readonly ServiceLifetime _lifetime;

    public AppRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped)
        : base(services, serviceInfo, configuration, lifetime)
    {
        _services = services;
        _configuration = configuration;
        _lifetime = lifetime;
    }

    protected override Assembly ApplicationLayerAssembly => Assembly.GetExecutingAssembly();
    protected override Assembly RepositoryLayerAssembly => typeof(ModelConfigurationContributor).Assembly;
    protected override Assembly DomainLayerAssembly => typeof(Product).Assembly;

    public override void AddApplication()
    {
        AddApplicaitonDefault();

        AddDomainSerivces<IDomainService>(sc =>
        {
            sc.TryAdd(new ServiceDescriptor(typeof(IProductRepository), typeof(ProductRepository), _lifetime));
            sc.TryAdd(new ServiceDescriptor(typeof(IWarehouseRepository), typeof(WarehouseRepository), _lifetime));
        });
        //rpc-rest
        var restPolicies = this.GenerateDefaultRefitPolicies();
        AddRestClient<IAdminRestClient>(ServiceAddressConsts.AdminDemoService, restPolicies);
        //rpc-event
        AddCapEventBus(DbTypes.MYSQL, [typeof(OrderCreatedEventSubscriber)]);
    }
}
