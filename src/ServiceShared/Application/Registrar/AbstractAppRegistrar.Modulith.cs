using Adnc.Infra.EventBus.Tracker;
using Adnc.Shared.Application.Mapper.AutoMapper;
using Adnc.Shared.Application.Trackers;
using Castle.DynamicProxy.Internal;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Adnc.Shared.Application.Registrar;

public abstract partial class AbstractAppRegistrar
{
    protected void AddApplicaitonModulith()
    {
        var redisSection = Configuration.GetRequiredSection(NodeConsts.Redis);
        var cachingSection = Configuration.GetRequiredSection(NodeConsts.Caching);
        var consulSection = Configuration.GetSection(NodeConsts.Consul);
        var configType = Configuration.GetValue<string>(NodeConsts.ConfigurationType);
        var registerType = Configuration.GetValue<string>(NodeConsts.RegisterType);
        bool enableConsul() => configType == ConfigurationTypeConsts.Consul || registerType == RegisteredTypeConsts.Consul;
        Services.AddIdGeneratorModule(redisSection, ServiceInfo.ShortName.Split('-')[0], Lifetime)
                     .AddRedisCachingModule(ApplicationLayerAssembly, redisSection, cachingSection, Lifetime)
                     .AddDapperModule(Lifetime)
                     .AddConsulModule(enableConsul, consulSection, null, Lifetime);

        AddEFCoreModuleForModulith();

        Services.AddValidatorsFromAssembly(ApplicationLayerAssembly, Lifetime);
        Services.AddAutoMapper(cfg => { }, ApplicationLayerAssembly);
        Services.TryAddSingleton<IObjectMapper, AutoMapperObject>();
        Services.TryAddSingleton(ServiceInfo);
        Services.TryAddSingleton(typeof(Lazy<>));
        Services.TryAdd(new ServiceDescriptor(typeof(UserContext), typeof(UserContext), Lifetime));
        Services.TryAdd(new ServiceDescriptor(typeof(IMessageTracker<>), typeof(DbEFCoreTracker<>), Lifetime));
        Services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, Channels.LogConsumersHostedService>());
        Services.TryAdd(new ServiceDescriptor(typeof(OperateLogInterceptor), typeof(OperateLogInterceptor), Lifetime));
        Services.TryAdd(new ServiceDescriptor(typeof(OperateLogAsyncInterceptor), typeof(OperateLogAsyncInterceptor), Lifetime));
        AddAppService();
    }

    protected virtual void AddEFCoreModuleForModulith()
    {
        var connString = Configuration[NodeConsts.Mysql_ConnectionString] ?? throw new InvalidOperationException($"Configuration value '{NodeConsts.Mysql_ConnectionString}' is not set.");

        AddOperater();

        var dbAction = GetDbBuilderAction();
        var mysqlAction = GetModulithMysqlBuilderAction();
        Services.AddEfCoreMySqlModule(connString, RepositoryOrDomainLayerAssembly, dbAction, mysqlAction, Lifetime);
    }

    protected virtual Action<MySqlDbContextOptionsBuilder> GetModulithMysqlBuilderAction()
    {
        var migratorProject = GetModulithMigratorProject();
        var migratorHistoryTable = GetModulithMigratorHistoryTable();
        return new Action<MySqlDbContextOptionsBuilder>(mySqlbuilder =>
        {
            mySqlbuilder
                    .MinBatchSize(4)
                    .MigrationsAssembly(migratorProject)
                    .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)
                    .MigrationsHistoryTable(migratorHistoryTable);
        });
    }

    protected virtual string GetModulithMigratorProject()
    {
        var hostAssemblyName = ServiceInfo.StartAssembly.GetName().Name ?? string.Empty;
        return hostAssemblyName.EndsWith(".Host", StringComparison.OrdinalIgnoreCase)
            ? hostAssemblyName.Replace(".Host", ".Migrations", StringComparison.OrdinalIgnoreCase)
            : hostAssemblyName;
    }

    protected virtual string GetModulithMigratorHistoryTable() => "__ef_history_modulith";
}
