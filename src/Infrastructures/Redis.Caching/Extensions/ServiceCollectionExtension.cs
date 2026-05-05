using Adnc.Infra.Redis.Caching;
using Adnc.Infra.Redis.Caching.Configurations;
using Adnc.Infra.Redis.Caching.Core.BloomFilter;
using Adnc.Infra.Redis.Caching.Core.Diagnostics.SkyApm;
using Adnc.Infra.Redis.Caching.Core.Interceptor;
using Adnc.Infra.Redis.Caching.Core.Interceptor.Castle;
using Adnc.Infra.Redis.Caching.Core.Preheater;
using Adnc.Infra.Redis.Caching.Provider;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SkyApm;
using SkyApm.Utilities.DependencyInjection;

namespace Microsoft.Extensions.DependencyInjection;

sealed file class RedisCachingModuleMarker;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddRedisCachingModule(this IServiceCollection services, Assembly? assembly, IConfigurationSection redisSection, IConfigurationSection cachingSection, ServiceLifetime lifetime = ServiceLifetime.Scoped)
    {
        ArgumentNullException.ThrowIfNull(services, nameof(services));
        ArgumentNullException.ThrowIfNull(redisSection, nameof(redisSection));
        ArgumentNullException.ThrowIfNull(cachingSection, nameof(cachingSection));

        if (services.HasRegistrationMarker<RedisCachingModuleMarker>())
        {
            return services;
        }

        services.AddRegistrationMarker<RedisCachingModuleMarker>();

        if (IsEnableSkyApm())
        {
            services.AddSkyApmExtensions().Services.AddSingleton<ITracingDiagnosticProcessor, CacheTracingDiagnosticProcessor>();
        }

        if (assembly is not null)
        {
            var preheatableImpl = assembly.ExportedTypes.SingleOrDefault(type => type.IsAssignableTo(typeof(ICachePreheatable)) && type.IsNotAbstractClass(true));
            if (preheatableImpl is not null)
            {
                services
                    .AddSingleton(preheatableImpl)
                    .AddSingleton(x => (ICachePreheatable)x.GetRequiredService(preheatableImpl))
                    .AddHostedService<CachingHostedService>();
            }

            var bloomFilterType = typeof(IBloomFilter);
            var bloomFilterImpls = assembly.ExportedTypes.Where(type => type.IsAssignableTo(bloomFilterType) && type.IsNotAbstractClass(true)).ToList();
            if (bloomFilterImpls.IsNotNullOrEmpty())
            {
                bloomFilterImpls.ForEach(implType => services.TryAddEnumerable(ServiceDescriptor.Singleton(bloomFilterType, implType)));
                services.TryAddEnumerable(ServiceDescriptor.Singleton<IBloomFilter, NullBloomFilter>());
                services.TryAddSingleton<BloomFilterFactory>();
                services.AddHostedService<BloomFilterHostedService>();
            }
        }

        services.AddRedisModule(redisSection)
                .Configure<CacheOptions>(cachingSection);
        services.TryAddSingleton<ICacheProvider, DefaultCachingProvider>();
        services.TryAddSingleton<ICachingKeyGenerator, DefaultCachingKeyGenerator>();

        services.TryAdd(new ServiceDescriptor(typeof(CachingInterceptor), typeof(CachingInterceptor), lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(CachingAsyncInterceptor), typeof(CachingAsyncInterceptor), lifetime));

        return services;
    }

    public static bool IsEnableSkyApm()
    {
        var env = Environment.GetEnvironmentVariable("ASPNETCORE_HOSTINGSTARTUPASSEMBLIES");
        if (string.IsNullOrWhiteSpace(env))
        {
            return false;
        }
        else
        {
            return env.Contains("SkyAPM.Agent.AspNetCore");
        }
    }
}
