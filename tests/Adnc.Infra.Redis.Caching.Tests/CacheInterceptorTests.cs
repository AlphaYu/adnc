using System.Reflection;
using Adnc.Infra.Redis.Caching.Core.Interceptor;
using Adnc.Infra.Redis.Caching.Core.Interceptor.Castle;
using Castle.DynamicProxy;

namespace Adnc.Infra.Redis.Caching.Tests;

public sealed class CacheInterceptorTests(CacheFixture fixture) : CacheTestBase(fixture), IClassFixture<CacheFixture>
{
    [Fact]
    public void Synchronous_cache_miss_invokes_method_and_caches_result()
    {
        var key = Key("interceptor-sync");
        var service = CreateService(key);

        Assert.Equal("sync-value", service.GetSync());
        Assert.Equal("sync-value", service.GetSync());
        Assert.Equal(1, service.Calls);
        Assert.Equal("sync-value", Cache.Get<string>(key).Value);
    }

    [Fact]
    public async Task Asynchronous_cache_miss_invokes_method_once_and_caches_result()
    {
        var key = Key("interceptor-async");
        var service = CreateService(key);

        Assert.Equal("async-value", await service.GetAsync());
        Assert.Equal("async-value", await service.GetAsync());
        Assert.Equal(1, service.Calls);
        Assert.Equal("async-value", (await Cache.GetAsync<string>(key)).Value);
    }

    [Fact]
    public async Task Synchronous_cache_hit_does_not_invoke_the_method()
    {
        var key = Key("interceptor-sync-hit");
        await Cache.SetAsync(key, "cached", TimeSpan.FromMinutes(1));
        var service = CreateService(key);

        Assert.Equal("cached", service.GetSync());
        Assert.Equal(0, service.Calls);
    }

    [Fact]
    public async Task Synchronous_cached_null_is_a_hit_and_does_not_invoke_the_method()
    {
        var key = Key("interceptor-sync-null");
        await Database.StringSetAsync(key, "null", TimeSpan.FromMinutes(1));
        var service = CreateService(key);

        Assert.Null(service.GetSync());
        Assert.Equal(0, service.Calls);
    }

    [Fact]
    public async Task Methods_without_attributes_execute_normally()
    {
        var service = CreateService(Key("interceptor-no-attribute"));

        Assert.Equal("plain", service.GetPlain());
        Assert.Equal("plain-async", await service.GetPlainAsync());
        Assert.Equal(2, service.Calls);
    }

    [Fact]
    public async Task High_availability_does_not_hide_business_exceptions()
    {
        var service = CreateService(Key("interceptor-business-error"));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.ThrowAsync());
        Assert.Equal("business failure", error.Message);
        Assert.Equal(1, service.Calls);
    }

    [Fact]
    public async Task High_availability_does_not_hide_cache_data_errors()
    {
        var key = Key("interceptor-cache-error");
        await Database.StringSetAsync(key, "{invalid", TimeSpan.FromMinutes(1));
        var service = CreateService(key);

        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => service.GetHighAvailabilityAsync());
        Assert.Equal(0, service.Calls);
    }

    [Fact]
    public async Task Eviction_runs_method_and_removes_cached_value()
    {
        var key = Key("interceptor-evict");
        await Cache.SetAsync(key, "value", TimeSpan.FromMinutes(1));
        var service = CreateService(key);

        await service.EvictAsync();

        Assert.Equal(1, service.Calls);
        Assert.False(await Cache.ExistsAsync(key));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Eviction_preserves_results_and_removes_cached_value(bool useAsync)
    {
        var key = Key("interceptor-evict-result");
        await Cache.SetAsync(key, "value", TimeSpan.FromMinutes(1));
        var service = CreateService(key);

        var result = useAsync ? await service.EvictResultAsync() : service.EvictSync();

        Assert.Equal("done", result);
        Assert.Equal(1, service.Calls);
        Assert.False(await Cache.ExistsAsync(key));
    }

    private InterceptedService CreateService(string key)
    {
        var interceptor = new CachingInterceptor(new CachingAsyncInterceptor(Cache, new FixedKeyGenerator(key)));
        return new ProxyGenerator().CreateClassProxy<InterceptedService>(interceptor);
    }

    private sealed class FixedKeyGenerator(string key) : ICachingKeyGenerator
    {
        public string GetCacheKey(MethodInfo methodInfo, object?[]? args, string prefix) => key;
        public string[] GetCacheKeys(MethodInfo methodInfo, object?[]? args, string prefix) => [key];
        public string GetCacheKeyPrefix(MethodInfo methodInfo, string prefix) => key;
    }

    public class InterceptedService
    {
        public int Calls { get; private set; }

        [CachingAble(IsHighAvailability = false)]
        public virtual string GetSync()
        {
            Calls++;
            return "sync-value";
        }

        [CachingAble(IsHighAvailability = false)]
        public virtual Task<string> GetAsync()
        {
            Calls++;
            return Task.FromResult("async-value");
        }

        [CachingEvict(CacheKeyPrefix = "test", IsHighAvailability = false)]
        public virtual Task EvictAsync()
        {
            Calls++;
            return Task.CompletedTask;
        }

        [CachingEvict(CacheKeyPrefix = "test", IsHighAvailability = false)]
        public virtual string EvictSync()
        {
            Calls++;
            return "done";
        }

        [CachingEvict(CacheKeyPrefix = "test", IsHighAvailability = false)]
        public virtual Task<string> EvictResultAsync()
        {
            Calls++;
            return Task.FromResult("done");
        }

        public virtual string GetPlain()
        {
            Calls++;
            return "plain";
        }

        public virtual Task<string> GetPlainAsync()
        {
            Calls++;
            return Task.FromResult("plain-async");
        }

        [CachingAble(IsHighAvailability = true)]
        public virtual Task<string> ThrowAsync()
        {
            Calls++;
            return Task.FromException<string>(new InvalidOperationException("business failure"));
        }

        [CachingAble(IsHighAvailability = true)]
        public virtual Task<string> GetHighAvailabilityAsync()
        {
            Calls++;
            return Task.FromResult("fallback");
        }
    }
}
