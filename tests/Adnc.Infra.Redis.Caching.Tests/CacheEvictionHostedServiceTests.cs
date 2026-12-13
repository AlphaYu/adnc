using System.Reflection;
using Adnc.Infra.Redis.Caching.Configurations;
using Adnc.Infra.Redis.Caching.Core;
using Adnc.Infra.Redis.Caching.Core.Interceptor;
using Adnc.Infra.Redis.Caching.Core.Interceptor.Castle;
using Adnc.Infra.Redis.Caching.Core.Preheater;
using Castle.DynamicProxy;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Adnc.Infra.Redis.Caching.Tests;

[CollectionDefinition("Cache eviction queue", DisableParallelization = true)]
public sealed class CacheEvictionQueueCollection;

[Collection("Cache eviction queue")]
public sealed class CacheEvictionHostedServiceTests
{
    [Fact]
    public void Eviction_worker_is_registered_without_a_preheater()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Redis:Provider"] = "StackExchange" })
            .Build();
        var services = new ServiceCollection()
            .AddRedisCachingModule(null, configuration.GetSection("Redis"), configuration.GetSection("Cache"));

        Assert.Contains(services, descriptor =>
            descriptor.ServiceType == typeof(IHostedService) &&
            descriptor.ImplementationType == typeof(CacheEvictionHostedService));
    }

    [Fact]
    public async Task Scheduled_deletion_waits_until_its_due_time()
    {
        var cache = DispatchProxy.Create<ICacheProvider, CacheProviderStub>();
        var provider = (CacheProviderStub)cache;
        var due = DateTime.UtcNow.AddMilliseconds(200);
        LocalVariables.Instance.Queue.Enqueue(new LocalVariables.Model([provider.Key], DateTime.Now.AddSeconds(-1))
        {
            NotBeforeUtc = due
        });

        using var worker = new CacheEvictionHostedService(NullLogger<CacheEvictionHostedService>.Instance, cache);
        await worker.StartAsync(CancellationToken.None);
        try
        {
            var removedAt = await provider.Removed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.True(removedAt >= due);
            Assert.Equal(1, provider.Attempts);
        }
        finally
        {
            await worker.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Expired_queue_entry_is_retried_until_removal_succeeds()
    {
        var cache = DispatchProxy.Create<ICacheProvider, CacheProviderStub>();
        var provider = (CacheProviderStub)cache;
        provider.FailuresRemaining = 2;
        LocalVariables.Instance.Queue.Enqueue(new LocalVariables.Model([provider.Key], DateTime.Now.AddSeconds(-1)));

        using var worker = new CacheEvictionHostedService(NullLogger<CacheEvictionHostedService>.Instance, cache);
        var started = DateTime.UtcNow;
        await worker.StartAsync(CancellationToken.None);
        try
        {
            var removedAt = await provider.Removed.Task.WaitAsync(TimeSpan.FromSeconds(8));
            Assert.Equal(3, provider.Attempts);
            Assert.True(removedAt >= started.AddSeconds(2));
        }
        finally
        {
            await worker.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Permanently_failed_queue_entry_is_abandoned_after_retry_limit()
    {
        var cache = DispatchProxy.Create<ICacheProvider, CacheProviderStub>();
        var provider = (CacheProviderStub)cache;
        provider.FailuresRemaining = int.MaxValue;
        provider.MaxRetryCount = 2;
        LocalVariables.Instance.Queue.Enqueue(new LocalVariables.Model([provider.Key], DateTime.Now.AddSeconds(-1)));

        using var worker = new CacheEvictionHostedService(NullLogger<CacheEvictionHostedService>.Instance, cache);
        await worker.StartAsync(CancellationToken.None);
        try
        {
            await provider.Exhausted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(2, provider.Attempts);
            Assert.DoesNotContain(LocalVariables.Instance.Queue, item => item.CacheKeys.Contains(provider.Key));
        }
        finally
        {
            await worker.StopAsync(CancellationToken.None);
        }
    }

    [Theory]
    [InlineData("sync")]
    [InlineData("task")]
    [InlineData("result")]
    public async Task Delayed_deletion_removes_value_repopulated_after_first_deletion(string kind)
    {
        var cache = DispatchProxy.Create<ICacheProvider, CacheProviderStub>();
        var provider = (CacheProviderStub)cache;
        provider.TrackBackgroundRemoval = false;
        var interceptor = new CachingInterceptor(new CachingAsyncInterceptor(cache, new FixedKeyGenerator(provider.Key)));
        var service = new ProxyGenerator().CreateClassProxy<CacheEvictionInterceptorTests.EvictionService>(interceptor);

        if (kind == "sync")
        {
            service.Sync();
        }
        else if (kind == "task")
        {
            await service.Task();
        }
        else
        {
            await service.Result();
        }

        provider.HasValue = true;
        provider.TrackBackgroundRemoval = true;
        using var worker = new CacheEvictionHostedService(NullLogger<CacheEvictionHostedService>.Instance, cache);
        await worker.StartAsync(CancellationToken.None);
        try
        {
            await provider.Removed.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(provider.HasValue);
            Assert.Equal(1, provider.Attempts);
        }
        finally
        {
            await worker.StopAsync(CancellationToken.None);
        }
    }

    private sealed class FixedKeyGenerator(string key) : ICachingKeyGenerator
    {
        public string GetCacheKey(MethodInfo methodInfo, object?[]? args, string prefix) => key;
        public string[] GetCacheKeys(MethodInfo methodInfo, object?[]? args, string prefix) => [key];
        public string GetCacheKeyPrefix(MethodInfo methodInfo, string prefix) => key;
    }

    public class CacheProviderStub : DispatchProxy
    {
        public string Key { get; } = Guid.NewGuid().ToString();
        public int Attempts { get; private set; }
        public int FailuresRemaining { get; set; }
        public int MaxRetryCount { get; set; } = 3;
        public bool HasValue { get; set; }
        public bool TrackBackgroundRemoval { get; set; } = true;
        public TaskCompletionSource<DateTime> Removed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Exhausted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod?.Name == "get_CacheOptions")
            {
                return Options.Create(new CacheOptions { LockMs = 50, PollyTimeoutSeconds = 10, MaxEvictionRetryCount = MaxRetryCount });
            }

            if (targetMethod?.Name == nameof(ICacheProvider.KeyExpire))
            {
                return null;
            }

            if (targetMethod?.Name == nameof(ICacheProvider.KeyExpireAsync))
            {
                return Task.CompletedTask;
            }

            if (targetMethod?.Name == nameof(ICacheProvider.RemoveAll))
            {
                HasValue = false;
                return null;
            }

            if (targetMethod?.Name == nameof(ICacheProvider.RemoveAllAsync))
            {
                var keys = (IEnumerable<string>)args![0]!;
                if (!keys.Contains(Key))
                {
                    return Task.CompletedTask;
                }

                HasValue = false;
                if (!TrackBackgroundRemoval)
                {
                    return Task.CompletedTask;
                }

                Attempts++;
                if (FailuresRemaining-- > 0)
                {
                    if (Attempts >= MaxRetryCount)
                    {
                        Exhausted.TrySetResult();
                    }

                    return Task.FromException(new InvalidOperationException("removal error"));
                }

                Removed.TrySetResult(DateTime.UtcNow);
                return Task.CompletedTask;
            }

            throw new NotSupportedException(targetMethod?.Name);
        }
    }
}
