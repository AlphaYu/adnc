using Adnc.Infra.EventBus.Tracker;
using Adnc.Infra.Repository.Interceptor.Castle;
using Adnc.Shared.Application.Mapper.AutoMapper;
using Adnc.Shared.Application.Trackers;
using Castle.DynamicProxy.Internal;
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
        ArgumentNullException.ThrowIfNull(serviceLifetime, $"{nameof(ServiceLifetime)} is null.");
        ArgumentNullException.ThrowIfNull(configuration, $"{nameof(IConfiguration)} is null.");

        Services = services;
        ServiceInfo = serviceInfo;
        Lifetime = serviceLifetime;
        Configuration = configuration;
    }

    public string Name => "application";
    protected abstract Assembly ApplicationLayerAssembly { get; }
    protected abstract Assembly RepositoryOrDomainLayerAssembly { get; }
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

    private void AddAppService()
    {
        Services.TryAddSingleton(new ProxyGenerator());
        var moduleName = GetModuleName();
        var options = new ProxyGenerationOptions
        {
            Selector = new InterceptorSelector()
        };

        var implTypes = ApplicationLayerAssembly.GetExportedTypes().Where(type => type.IsClass && type.IsNotAbstractClass(true) && type.IsAssignableTo(typeof(IAppService))).ToList();
        implTypes?.ForEach(implType =>
        {
            var allInterfaces = implType.GetAllInterfaces().ToList();
            var serviceType = allInterfaces.FirstOrDefault(x => x.IsAssignableTo(typeof(IAppService)));
            if (serviceType is not null)
            {
                Services.TryAdd(new ServiceDescriptor(implType, implType, Lifetime));
                Services.TryAdd(new ServiceDescriptor(serviceType, sp =>
                {
                    var interfaceToProxy = serviceType;
                    var target = sp.GetRequiredService(implType);
                    var interceptors = CreateAppServiceInterceptors(sp, moduleName);
                    var proxyGenerator = sp.GetRequiredService<ProxyGenerator>();
                    var proxy = proxyGenerator.CreateInterfaceProxyWithTargetInterface(interfaceToProxy, target, options, interceptors);
                    return proxy;
                }, Lifetime));
            }
        });
    }

    private IInterceptor[] CreateAppServiceInterceptors(IServiceProvider serviceProvider, string moduleName)
    {
        return InterceptorSelector.DefaultInterceptors
                                  .Select(type => ResolveAppServiceInterceptor(serviceProvider, type, moduleName))
                                  .ToArray();
    }

    private IInterceptor ResolveAppServiceInterceptor(IServiceProvider serviceProvider, Type interceptorType, string moduleName)
    {
        if (interceptorType == typeof(UowInterceptor))
        {
            return new UowInterceptor(new UowAsyncInterceptor(serviceProvider.GetRequiredService<IUnitOfWorkFactory>(), moduleName));
        }

        return serviceProvider.GetRequiredService(interceptorType) as IInterceptor
            ?? throw new InvalidOperationException($"{interceptorType.FullName} is not registered as {nameof(IInterceptor)}.");
    }
}
