using Adnc.Infra.EventBus.Tracker;
using Adnc.Shared.Application.Mapper.AutoMapper;
using Adnc.Shared.Application.Trackers;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Adnc.Shared.Application.Registrar;

sealed file class ApplicaitonModulithMarker;

public abstract partial class AbstractAppRegistrar
{
    protected void AddApplModulithDefault()
    {
        if (!Services.HasRegistrationMarker<ApplicaitonModulithMarker>())
        {
            var redisSection = Configuration.GetRequiredSection(NodeConsts.Redis);
            var cachingSection = Configuration.GetRequiredSection(NodeConsts.Caching);
            var consulSection = Configuration.GetSection(NodeConsts.Consul);
            var configType = Configuration.GetValue<string>(NodeConsts.ConfigurationType);
            bool enableConsul() => configType == ConfigurationTypeConsts.Consul;
            Services.AddIdGeneratorModule(redisSection, ServiceInfo.ShortName.Split('-')[0], Lifetime)
                         .AddRedisCachingModule(ApplicationLayerAssembly, redisSection, cachingSection, Lifetime)
                         .AddDapperModule(Lifetime)
                         .AddConsulModule(enableConsul, consulSection, null, Lifetime);

            Services.TryAddSingleton<IObjectMapper, AutoMapperObject>();
            Services.TryAddSingleton(ServiceInfo);
            Services.TryAddSingleton(typeof(Lazy<>));
            Services.TryAdd(new ServiceDescriptor(typeof(UserContext), typeof(UserContext), Lifetime));
            Services.TryAdd(new ServiceDescriptor(typeof(IMessageTracker<>), typeof(DbEFCoreTracker<>), Lifetime));
            Services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, Channels.LogConsumersHostedService>());
            Services.TryAdd(new ServiceDescriptor(typeof(OperateLogInterceptor), typeof(OperateLogInterceptor), Lifetime));
            Services.TryAdd(new ServiceDescriptor(typeof(OperateLogAsyncInterceptor), typeof(OperateLogAsyncInterceptor), Lifetime));

            AddOperater();
        }

        // 每个模块都需要注册自己的 Validators 和 AutoMapper Profile
        Services.AddValidatorsFromAssembly(ApplicationLayerAssembly, Lifetime, includeInternalTypes: true);
        Services.AddAutoMapper(cfg => { }, ApplicationLayerAssembly);

        Services.AddEfRepository(RepositoryOrDomainLayerAssembly, Lifetime);
        Services.AddEntityInfo(RepositoryOrDomainLayerAssembly);
        AddAppService();
    }
}
