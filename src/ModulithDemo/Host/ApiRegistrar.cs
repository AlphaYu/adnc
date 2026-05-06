using Adnc.Infra.Repository.EfCore;

namespace Adnc.Modulith.Host;

public sealed class ApiRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration) : AbstractWebApiRegistrar(services, serviceInfo, configuration)
{
    private readonly IServiceCollection _services = services;
    private readonly IServiceInfo _serviceInfo = serviceInfo;
    private readonly IConfiguration _configuration = configuration;

    public override void AddAdnc()
    {
        _services.AddModulithEFCoreDbContext(_serviceInfo, _configuration);
        new global::Adnc.Modulith.Customer.Application.AppRegistrar(_services, _serviceInfo, _configuration).AddApplication();
        new global::Adnc.Modulith.Catalog.Application.AppRegistrar(_services, _serviceInfo, _configuration).AddApplication();
        new global::Adnc.Modulith.Ordering.Application.AppRegistrar(_services, _serviceInfo, _configuration).AddApplication();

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
    }
}
