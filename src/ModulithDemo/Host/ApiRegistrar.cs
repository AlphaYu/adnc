using Adnc.Shared.WebApi.Authorization;

namespace Adnc.Modulith.Host;

internal sealed class ApiRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration) : AbstractWebApiRegistrar(services, serviceInfo, configuration)
{
    private readonly IServiceCollection _services = services;
    private readonly IServiceInfo _serviceInfo = serviceInfo;
    private readonly IConfiguration _configuration = configuration;

    public override void AddAdnc()
    {
        var connString = _configuration[NodeConsts.Mysql_ConnectionString] ?? throw new InvalidOperationException($"Configuration value '{NodeConsts.Mysql_ConnectionString}' is not set.");
        var migratorProject = "Adnc.Modulith.Migrations";
        _services.AddModulithEFCoreMySqlDbContext(connString, migratorProject);

        foreach (var module in ModulithModules.All)
        {
            module.AddApplication(_services, _serviceInfo, _configuration);
        }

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
            options.AllowAnonymousExplicit = true;
            options.AuthorizationPolicy = capPolicy;
        });
    }
}
