using Adnc.Infra.EventBus.Tracker;
using Adnc.Shared.Application.Mapper.Mapster;
using Adnc.Shared.Application.Trackers;
using Castle.DynamicProxy.Internal;
using Mapster;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Adnc.Shared.Application.Registrar;

/// <summary>
/// Application dependency registrar
/// </summary>
public abstract partial class AbstractAppRegistrar
{
    public AbstractAppRegistrar(IServiceCollection services, IServiceInfo serviceInfo, IConfiguration configuration, ServiceLifetime serviceLifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services, $"{nameof(IServiceCollection)} is null.");
        ArgumentNullException.ThrowIfNull(serviceInfo, $"{nameof(IServiceInfo)} is null.");
        ArgumentNullException.ThrowIfNull(configuration, $"{nameof(IConfiguration)} is null.");

        Services = services;
        ServiceInfo = serviceInfo;
        Lifetime = serviceLifetime;
        Configuration = configuration;
    }

    public string Name => "application";
    protected abstract Assembly ApplicationLayerAssembly { get; }
    protected abstract Assembly RepositoryLayerAssembly { get; }
    protected virtual Assembly? DomainLayerAssembly { get; }
    internal IServiceCollection Services { get; init; }
    internal IConfiguration Configuration { get; init; }
    internal IServiceInfo ServiceInfo { get; init; }
    internal ServiceLifetime Lifetime { get; init; }

    /// <summary>
    /// Registers all services.
    /// </summary>
    public abstract void AddApplication();

    /// <summary>
    /// Registers common adnc.application services.
    /// </summary>
    protected void AddApplicaitonDefault()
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

        AddEFCoreModule();

        Services.AddValidatorsFromAssembly(ApplicationLayerAssembly, Lifetime, includeInternalTypes: true);
        Services.TryAddSingleton(TypeAdapterConfig.GlobalSettings);
        TypeAdapterConfig.GlobalSettings.Scan(ApplicationLayerAssembly);
        Services.TryAddSingleton<IObjectMapper, MapsterObject>();
        Services.TryAddSingleton(ServiceInfo);
        Services.TryAddSingleton(typeof(Lazy<>));
        Services.TryAdd(new ServiceDescriptor(typeof(UserContext), typeof(UserContext), Lifetime));
        Services.TryAdd(new ServiceDescriptor(typeof(IMessageTracker<>), typeof(DbEFCoreTracker<>), Lifetime));
        Services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, Channels.LogConsumersHostedService>());
        Services.TryAdd(new ServiceDescriptor(typeof(OperateLogInterceptor), typeof(OperateLogInterceptor), Lifetime));
        Services.TryAdd(new ServiceDescriptor(typeof(OperateLogAsyncInterceptor), typeof(OperateLogAsyncInterceptor), Lifetime));
        Services.TryAddSingleton<ICachingKeyGenerator, DefaultCachingKeyGenerator>();
        Services.TryAdd(new ServiceDescriptor(typeof(CachingInterceptor), typeof(CachingInterceptor), Lifetime));
        Services.TryAdd(new ServiceDescriptor(typeof(CachingAsyncInterceptor), typeof(CachingAsyncInterceptor), Lifetime));
        Services.TryAdd(new ServiceDescriptor(typeof(UowInterceptor), typeof(UowInterceptor), Lifetime));
        Services.TryAdd(new ServiceDescriptor(typeof(UowAsyncInterceptor), typeof(UowAsyncInterceptor), Lifetime));
        AddAppService();
    }

    private void AddAppService()
    {
        Services.TryAddSingleton(new ProxyGenerator());
        var options = new ProxyGenerationOptions
        {
            Selector = new InterceptorSelector()
        };

        var markerTypes = new[] { typeof(IAppService), typeof(IAppFacade) };
        var implTypes = ApplicationLayerAssembly.GetTypes().Where(type => type.IsClass && type.IsNotAbstractClass(false) && markerTypes.Any(markerType => type.IsAssignableTo(markerType))).ToList();
        implTypes?.ForEach(implType =>
        {
            var allInterfaces = implType.GetAllInterfaces().ToList();
            var serviceTypes = allInterfaces.Where(x => !markerTypes.Contains(x) && markerTypes.Any(markerType => x.IsAssignableTo(markerType))).ToList();
            if (serviceTypes.IsNullOrEmpty())
            {
                return;
            }
            Services.TryAdd(new ServiceDescriptor(implType, implType, Lifetime));
            serviceTypes.ForEach(serviceType =>
            {
                Services.TryAdd(new ServiceDescriptor(serviceType, sp =>
                {
                    var interfaceToProxy = serviceType;
                    var target = sp.GetRequiredService(implType);
                    var interceptors = InterceptorSelector.DefaultInterceptors.Select(type => sp.GetRequiredService(type) as IInterceptor).ToArray(); ;
                    var proxyGenerator = sp.GetRequiredService<ProxyGenerator>();
                    var proxy = proxyGenerator.CreateInterfaceProxyWithTargetInterface(interfaceToProxy, target, options, interceptors);
                    return proxy;
                }, Lifetime));
            });
        });
    }
}
