using Adnc.Demo.Remote.Http;
using Adnc.Demo.Whse.Domain.Entities;
using Adnc.Shared;
using Adnc.Shared.Application.Extensions;
using Adnc.Shared.Application.Registrar;
using Microsoft.Extensions.Configuration;

namespace Adnc.Demo.Whse.Application;

public sealed class AppRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    : AbstractAppRegistrar(services, serviceInfo, configuration, lifetime)
{
    private readonly IServiceCollection _services = services;
    //private readonly IServiceInfo _serviceInfo = serviceInfo;
    private readonly IConfiguration _configuration = configuration;
    private readonly ServiceLifetime _lifetime = lifetime;

    protected override Assembly ApplicationLayerAssembly => Assembly.GetExecutingAssembly();

    protected override Assembly RepositoryOrDomainLayerAssembly => typeof(EntityInfo).Assembly;

    protected override string GetMigratorProject()
    {
        var assemblyName = base.GetMigratorProject();
        var lastName = assemblyName.Split('.').Last();
        return assemblyName.Replace($".{lastName}", ".Migrations");
    }

    public override void AddApplication()
    {
        AddApplicaitonDefault();

        AddDomainSerivces<IDomainService>();
        //rpc-rest
        var restPolicies = this.GenerateDefaultRefitPolicies();
        AddRestClient<IAdminRestClient>(ServiceAddressConsts.AdminDemoService, restPolicies);
        //rpc-event
        AddCapEventBus(DbTypes.SQLSERVER, [typeof(OrderCreatedEventSubscriber)]);
    }

    protected override void AddEFCoreModule()
    {
        AddOperater();

        var moduleName = GetModuleName();
        var dbAction = GetDbBuilderAction();
        var sqlServerAction = GetSqlServerBuilderAction();
        var connString = _configuration[NodeConsts.SqlServer_ConnectionString] ?? throw new InvalidOperationException($"Configuration value '{NodeConsts.SqlServer_ConnectionString}' is not set.");
        _services.AddEfCoreSqlServerModule(moduleName, connString, RepositoryOrDomainLayerAssembly, dbAction, sqlServerAction, _lifetime);
    }
}
