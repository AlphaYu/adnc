using System.Reflection;
using Adnc.Infra.Redis.Caching.Configurations;
using Adnc.Infra.Redis.Caching.Core;
using Adnc.Infra.Redis.Caching.Core.Interceptor;
using Adnc.Infra.Redis.Caching.Core.Interceptor.Castle;
using Castle.DynamicProxy;
using Microsoft.Extensions.Options;

namespace Adnc.Infra.Redis.Caching.Tests;

public sealed class CacheEvictionInterceptorTests
{
    [Theory]
    [InlineData("sync")]
    [InlineData("task")]
    [InlineData("result")]
    public void Conflicting_cache_attributes_are_rejected_before_business_or_cache_access(string kind)
    {
        var (service, provider) = CreateService();

        var error = Assert.Throws<InvalidOperationException>(() =>
        {
            switch (kind)
            {
                case "sync":
                    service.ConflictingSync();
                    break;
                case "task":
                    _ = service.ConflictingTask();
                    break;
                default:
                    _ = service.ConflictingResult();
                    break;
            }
        });

        Assert.Contains(nameof(CachingAbleAttribute), error.Message);
        Assert.Contains(nameof(CachingEvictAttribute), error.Message);
        Assert.Equal(0, service.Calls);
        Assert.Empty(provider.Events);
    }

    [Fact]
    public void Conflicting_attributes_on_interface_methods_are_rejected()
    {
        var cache = DispatchProxy.Create<ICacheProvider, CacheProviderStub>();
        var provider = (CacheProviderStub)cache;
        var interceptor = new CachingInterceptor(new CachingAsyncInterceptor(cache, new FixedKeyGenerator(provider.Key)));
        var target = new ConflictingService();
        var service = new ProxyGenerator().CreateInterfaceProxyWithTarget<IConflictingService>(target, interceptor);

        Assert.Throws<InvalidOperationException>(() => service.Run());
        Assert.False(target.Called);
        Assert.Empty(provider.Events);
    }

    [Theory]
    [InlineData("sync")]
    [InlineData("task")]
    [InlineData("result")]
    public async Task Successful_business_operation_prepares_then_removes_cache(string kind)
    {
        var (service, provider) = CreateService();
        var started = DateTime.UtcNow;

        Assert.Equal("done", await Invoke(service, kind, strict: false));
        Assert.Equal(1, service.Calls);
        Assert.Equal(["expire", "business", "remove"], provider.Events);
        Assert.Equal(kind == "sync" ? 1 : 0, provider.SyncExpirations);
        Assert.Equal(kind == "sync" ? 0 : 1, provider.AsyncExpirations);
        var delayed = Assert.Single(LocalVariables.Instance.Queue, item => item.CacheKeys.Contains(provider.Key));
        Assert.True(delayed.NotBeforeUtc >= started.AddSeconds(1));
    }

    [Theory]
    [InlineData("task")]
    [InlineData("result")]
    public async Task Asynchronous_expiration_continues_to_the_business_method_once(string kind)
    {
        var (service, provider) = CreateService();
        provider.ExpirationGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var operation = Invoke(service, kind, strict: false);
        Assert.False(operation.IsCompleted);
        Assert.Equal(["expire"], provider.Events);
        provider.ExpirationGate.SetResult();

        Assert.Equal("done", await operation.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, service.Calls);
        Assert.Equal(["expire", "business", "remove"], provider.Events);
    }

    [Theory]
    [InlineData("sync")]
    [InlineData("task")]
    [InlineData("result")]
    public async Task Business_errors_propagate_without_removing_cache(string kind)
    {
        var (service, provider) = CreateService();
        service.FailBusiness = true;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Invoke(service, kind, strict: false));
        Assert.Equal("business error", error.Message);
        Assert.Equal(1, service.Calls);
        Assert.Equal(["expire", "business"], provider.Events);
        Assert.DoesNotContain(LocalVariables.Instance.Queue, item => item.CacheKeys.Contains(provider.Key));
    }

    [Theory]
    [InlineData("sync")]
    [InlineData("task")]
    [InlineData("result")]
    public async Task High_availability_continues_after_expiration_failure(string kind)
    {
        var (service, provider) = CreateService();
        provider.FailExpiration = true;

        Assert.Equal("done", await Invoke(service, kind, strict: false));
        Assert.Equal(1, service.Calls);
        Assert.Equal(["expire", "business", "remove"], provider.Events);
    }

    [Theory]
    [InlineData("sync")]
    [InlineData("task")]
    [InlineData("result")]
    public async Task Strict_mode_stops_before_business_on_expiration_failure(string kind)
    {
        var (service, provider) = CreateService();
        provider.FailExpiration = true;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Invoke(service, kind, strict: true));
        Assert.Equal("expiration error", error.Message);
        Assert.Equal(0, service.Calls);
        Assert.Equal(["expire"], provider.Events);
    }

    [Theory]
    [InlineData("sync")]
    [InlineData("task")]
    [InlineData("result")]
    public async Task High_availability_returns_business_result_when_removal_fails(string kind)
    {
        var (service, provider) = CreateService();
        provider.FailRemoval = true;

        Assert.Equal("done", await Invoke(service, kind, strict: false));
        Assert.Equal(1, service.Calls);
        Assert.Equal(["expire", "business", "remove"], provider.Events);
        Assert.Contains(LocalVariables.Instance.Queue, item => item.CacheKeys.Contains(provider.Key));
    }

    [Fact]
    public async Task High_availability_attempts_removal_even_when_expiration_and_removal_both_fail()
    {
        var (service, provider) = CreateService();
        provider.FailExpiration = true;
        provider.FailRemoval = true;

        Assert.Equal("done", await Invoke(service, "result", strict: false));
        Assert.Equal(1, service.Calls);
        Assert.Equal(["expire", "business", "remove"], provider.Events);
        Assert.Contains(LocalVariables.Instance.Queue, item => item.CacheKeys.Contains(provider.Key));
    }

    [Theory]
    [InlineData("sync")]
    [InlineData("task")]
    [InlineData("result")]
    public async Task Strict_mode_propagates_removal_failure_after_business(string kind)
    {
        var (service, provider) = CreateService();
        provider.FailRemoval = true;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Invoke(service, kind, strict: true));
        Assert.Equal("removal error", error.Message);
        Assert.Equal(1, service.Calls);
        Assert.Equal(["expire", "business", "remove"], provider.Events);
        Assert.Contains(LocalVariables.Instance.Queue, item => item.CacheKeys.Contains(provider.Key));
    }

    [Theory]
    [InlineData("sync")]
    [InlineData("task")]
    [InlineData("result")]
    public async Task Slow_business_is_not_interrupted_by_cache_eviction(string kind)
    {
        var (service, provider) = CreateService();
        service.BusinessDelayMs = 1300;

        Assert.Equal("done", await Invoke(service, kind, strict: true));

        Assert.Equal(1, service.Calls);
        Assert.Equal(["expire", "business", "remove"], provider.Events);
    }

    private static (EvictionService Service, CacheProviderStub Provider) CreateService()
    {
        var cache = DispatchProxy.Create<ICacheProvider, CacheProviderStub>();
        var provider = (CacheProviderStub)cache;
        var interceptor = new CachingInterceptor(new CachingAsyncInterceptor(cache, new FixedKeyGenerator(provider.Key)));
        var service = new ProxyGenerator().CreateClassProxy<EvictionService>(interceptor);
        service.Events = provider.Events;
        return (service, provider);
    }

    private static async Task<string> Invoke(EvictionService service, string kind, bool strict)
    {
        if (kind == "sync")
        {
            return strict ? service.SyncStrict() : service.Sync();
        }

        if (kind == "task")
        {
            await (strict ? service.TaskStrict() : service.Task());
            return "done";
        }

        return await (strict ? service.ResultStrict() : service.Result());
    }

    private sealed class FixedKeyGenerator(string key) : ICachingKeyGenerator
    {
        public string GetCacheKey(MethodInfo methodInfo, object?[]? args, string prefix) => key;
        public string[] GetCacheKeys(MethodInfo methodInfo, object?[]? args, string prefix) => [key];
        public string GetCacheKeyPrefix(MethodInfo methodInfo, string prefix) => key;
    }

    public interface IConflictingService
    {
        [CachingAble]
        [CachingEvict(CacheKeyPrefix = "test")]
        void Run();
    }

    public sealed class ConflictingService : IConflictingService
    {
        public bool Called { get; private set; }
        public void Run() => Called = true;
    }

    public class CacheProviderStub : DispatchProxy
    {
        public string Key { get; } = Guid.NewGuid().ToString();
        public List<string> Events { get; } = [];
        public bool FailExpiration { get; set; }
        public bool FailRemoval { get; set; }
        public int SyncExpirations { get; private set; }
        public int AsyncExpirations { get; private set; }
        public TaskCompletionSource? ExpirationGate { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case "get_CacheOptions":
                    return Options.Create(new CacheOptions { PollyTimeoutSeconds = 1 });
                case nameof(ICacheProvider.KeyExpire):
                    Events.Add("expire");
                    SyncExpirations++;
                    if (FailExpiration)
                    {
                        throw new InvalidOperationException("expiration error");
                    }
                    return null;
                case nameof(ICacheProvider.KeyExpireAsync):
                    Events.Add("expire");
                    AsyncExpirations++;
                    return FailExpiration ? System.Threading.Tasks.Task.FromException(new InvalidOperationException("expiration error")) : ExpirationGate?.Task ?? System.Threading.Tasks.Task.CompletedTask;
                case nameof(ICacheProvider.RemoveAll):
                    Events.Add("remove");
                    if (FailRemoval)
                    {
                        throw new InvalidOperationException("removal error");
                    }
                    return null;
                case nameof(ICacheProvider.RemoveAllAsync):
                    Events.Add("remove");
                    return FailRemoval ? System.Threading.Tasks.Task.FromException(new InvalidOperationException("removal error")) : System.Threading.Tasks.Task.CompletedTask;
                default:
                    throw new NotSupportedException(targetMethod?.Name);
            }
        }
    }

    public class EvictionService
    {
        public List<string> Events { get; set; } = [];
        public int Calls { get; private set; }
        public bool FailBusiness { get; set; }
        public int BusinessDelayMs { get; set; }

        [CachingEvict(CacheKeyPrefix = "test", IsHighAvailability = true)]
        public virtual string Sync() => Execute();

        [CachingEvict(CacheKeyPrefix = "test", IsHighAvailability = true)]
        public virtual async Task Task()
        {
            await System.Threading.Tasks.Task.Yield();
            Execute();
        }

        [CachingEvict(CacheKeyPrefix = "test", IsHighAvailability = true)]
        public virtual async Task<string> Result()
        {
            await System.Threading.Tasks.Task.Yield();
            return Execute();
        }

        [CachingEvict(CacheKeyPrefix = "test")]
        public virtual string SyncStrict() => Execute();

        [CachingEvict(CacheKeyPrefix = "test")]
        public virtual async Task TaskStrict()
        {
            await System.Threading.Tasks.Task.Yield();
            Execute();
        }

        [CachingEvict(CacheKeyPrefix = "test")]
        public virtual async Task<string> ResultStrict()
        {
            await System.Threading.Tasks.Task.Yield();
            return Execute();
        }

        [CachingAble]
        [CachingEvict(CacheKeyPrefix = "test")]
        public virtual string ConflictingSync() => Execute();

        [CachingAble]
        [CachingEvict(CacheKeyPrefix = "test")]
        public virtual Task ConflictingTask() => System.Threading.Tasks.Task.CompletedTask;

        [CachingAble]
        [CachingEvict(CacheKeyPrefix = "test")]
        public virtual Task<string> ConflictingResult() => System.Threading.Tasks.Task.FromResult(Execute());

        private string Execute()
        {
            if (BusinessDelayMs > 0)
            {
                Thread.Sleep(BusinessDelayMs);
            }

            Events.Add("business");
            Calls++;
            if (FailBusiness)
            {
                throw new InvalidOperationException("business error");
            }
            return "done";
        }
    }
}
