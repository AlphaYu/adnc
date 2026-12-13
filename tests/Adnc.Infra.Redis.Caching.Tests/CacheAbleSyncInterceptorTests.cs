using System.Reflection;
using Adnc.Infra.Redis.Caching.Core;
using Adnc.Infra.Redis.Caching.Core.Interceptor;
using Adnc.Infra.Redis.Caching.Core.Interceptor.Castle;
using Castle.DynamicProxy;

namespace Adnc.Infra.Redis.Caching.Tests;

public sealed class CacheAbleSyncInterceptorTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Void_and_non_generic_task_execute_without_cache_and_propagate_errors(bool failBusiness)
    {
        var (service, provider) = CreateService();
        provider.FailRead = true;
        service.FailBusiness = failBusiness;

        if (failBusiness)
        {
            Assert.Equal("business error", Assert.Throws<InvalidOperationException>(() => service.Run()).Message);
            Assert.Equal("business error", (await Assert.ThrowsAsync<InvalidOperationException>(() => service.RunAsync())).Message);
        }
        else
        {
            service.Run();
            await service.RunAsync();
        }

        Assert.Equal(2, service.Calls);
        Assert.Equal(0, provider.Reads);
        Assert.Equal(0, provider.Writes);
    }

    [Theory]
    [InlineData(true, "cached", "cached", 0)]
    [InlineData(true, null, null, 0)]
    [InlineData(false, null, "business", 1)]
    public void Reads_once_and_distinguishes_hits_from_misses(bool hit, string? cached, string? expected, int calls)
    {
        var (service, provider) = CreateService();
        provider.Hit = hit;
        provider.Cached = cached;

        Assert.Equal(expected, service.Get());
        Assert.Equal(calls, service.Calls);
        Assert.Equal(1, provider.Reads);
        Assert.Equal(calls, provider.Writes);
        Assert.Equal(typeof(string), provider.RequestedType);
    }

    [Fact]
    public void High_availability_executes_business_after_read_failure()
    {
        var (service, provider) = CreateService();
        provider.FailRead = true;

        Assert.Equal("business", service.Get());
        Assert.Equal(1, service.Calls);
        Assert.Equal(1, provider.Writes);
    }

    [Fact]
    public void High_availability_returns_business_result_after_write_failure()
    {
        var (service, provider) = CreateService();
        provider.FailWrite = true;

        Assert.Equal("business", service.Get());
        Assert.Equal(1, service.Calls);
        Assert.Equal(1, provider.Writes);
    }

    [Fact]
    public void Business_errors_are_not_suppressed()
    {
        var (service, provider) = CreateService();
        service.FailBusiness = true;

        var error = Assert.Throws<InvalidOperationException>(() => service.Get());
        Assert.Equal("business error", error.Message);
        Assert.Equal(1, service.Calls);
        Assert.Equal(0, provider.Writes);
    }

    [Fact]
    public void Strict_mode_propagates_read_and_write_errors()
    {
        var (service, provider) = CreateService();
        provider.FailRead = true;
        Assert.Equal("read error", Assert.Throws<InvalidOperationException>(() => service.GetStrict()).Message);
        Assert.Equal(0, service.Calls);

        provider.FailRead = false;
        provider.FailWrite = true;
        Assert.Equal("write error", Assert.Throws<InvalidOperationException>(() => service.GetStrict()).Message);
        Assert.Equal(1, service.Calls);
    }

    private static (CachedService Service, CacheProviderStub Provider) CreateService()
    {
        var cache = DispatchProxy.Create<ICacheProvider, CacheProviderStub>();
        var provider = (CacheProviderStub)cache;
        var interceptor = new CachingInterceptor(new CachingAsyncInterceptor(cache, new FixedKeyGenerator()));
        return (new ProxyGenerator().CreateClassProxy<CachedService>(interceptor), provider);
    }

    private sealed class FixedKeyGenerator : ICachingKeyGenerator
    {
        public string GetCacheKey(MethodInfo methodInfo, object?[]? args, string prefix) => "test";
        public string[] GetCacheKeys(MethodInfo methodInfo, object?[]? args, string prefix) => ["test"];
        public string GetCacheKeyPrefix(MethodInfo methodInfo, string prefix) => "test";
    }

    public class CacheProviderStub : DispatchProxy
    {
        public bool Hit { get; set; }
        public object? Cached { get; set; }
        public bool FailRead { get; set; }
        public bool FailWrite { get; set; }
        public int Reads { get; private set; }
        public int Writes { get; private set; }
        public Type? RequestedType { get; private set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case nameof(ICacheProvider.Get):
                    Reads++;
                    RequestedType = (Type?)args?[1];
                    if (FailRead)
                    {
                        throw new InvalidOperationException("read error");
                    }
                    return new CacheValue<object?>(Cached, Hit);
                case nameof(ICacheProvider.Set):
                    Writes++;
                    if (FailWrite)
                    {
                        throw new InvalidOperationException("write error");
                    }
                    return null;
                default:
                    throw new NotSupportedException(targetMethod?.Name);
            }
        }
    }

    public class CachedService
    {
        public int Calls { get; private set; }
        public bool FailBusiness { get; set; }

        [CachingAble]
        public virtual string Get() => Execute();

        [CachingAble(IsHighAvailability = false)]
        public virtual string GetStrict() => Execute();

        [CachingAble]
        public virtual void Run() => Execute();

        [CachingAble]
        public virtual async Task RunAsync()
        {
            await Task.Yield();
            Execute();
        }

        private string Execute()
        {
            Calls++;
            if (FailBusiness)
            {
                throw new InvalidOperationException("business error");
            }
            return "business";
        }
    }
}
