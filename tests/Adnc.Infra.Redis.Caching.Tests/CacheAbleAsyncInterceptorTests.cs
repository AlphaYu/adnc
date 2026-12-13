using System.Reflection;
using Adnc.Infra.Redis.Caching.Core;
using Adnc.Infra.Redis.Caching.Core.Interceptor;
using Adnc.Infra.Redis.Caching.Core.Interceptor.Castle;
using Castle.DynamicProxy;

namespace Adnc.Infra.Redis.Caching.Tests;

public sealed class CacheAbleAsyncInterceptorTests
{
    [Theory]
    [InlineData(true, "cached", "cached", 0)]
    [InlineData(true, null, null, 0)]
    [InlineData(false, null, "business", 1)]
    public async Task Reads_cache_and_distinguishes_hits_from_misses(bool hit, string? cached, string? expected, int calls)
    {
        var (service, provider) = CreateService();
        provider.Hit = hit;
        provider.Cached = cached;

        Assert.Equal(expected, await service.Get());
        Assert.Equal(calls, service.Calls);
        Assert.Equal(1, provider.Reads);
        Assert.Equal(calls, provider.Writes);
    }

    [Fact]
    public async Task Delayed_cache_miss_executes_business_only_once()
    {
        var (service, provider) = CreateService();
        provider.ReadGate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        var operation = service.Get();
        Assert.False(operation.IsCompleted);
        Assert.Equal(0, service.Calls);
        provider.ReadGate.SetResult(CacheValue<string?>.NoValue);

        Assert.Equal("business", await operation.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, service.Calls);
        Assert.Equal(1, provider.Reads);
        Assert.Equal(1, provider.Writes);
    }

    [Fact]
    public async Task Business_null_is_returned_without_being_cached()
    {
        var (service, provider) = CreateService();
        service.ReturnNull = true;

        Assert.Null(await service.Get());
        Assert.Equal(1, service.Calls);
        Assert.Equal(0, provider.Writes);
    }

    [Fact]
    public async Task High_availability_executes_business_after_read_failure()
    {
        var (service, provider) = CreateService();
        provider.FailRead = true;

        Assert.Equal("business", await service.Get());
        Assert.Equal(1, service.Calls);
        Assert.Equal(1, provider.Writes);
    }

    [Fact]
    public async Task High_availability_returns_business_result_after_write_failure()
    {
        var (service, provider) = CreateService();
        provider.FailWrite = true;

        Assert.Equal("business", await service.Get());
        Assert.Equal(1, service.Calls);
        Assert.Equal(1, provider.Writes);
    }

    [Fact]
    public async Task Cache_write_is_awaited_before_returning_business_result()
    {
        var (service, provider) = CreateService();
        provider.WriteGate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        var operation = service.Get();
        await provider.WriteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(operation.IsCompleted);
        provider.WriteGate.SetResult();

        Assert.Equal("business", await operation.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, service.Calls);
        Assert.Equal(1, provider.Writes);
    }

    [Fact]
    public async Task Business_errors_are_not_suppressed()
    {
        var (service, provider) = CreateService();
        service.FailBusiness = true;

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.Get());
        Assert.Equal("business error", error.Message);
        Assert.Equal(1, service.Calls);
        Assert.Equal(0, provider.Writes);
    }

    [Fact]
    public async Task Strict_mode_propagates_read_and_write_errors()
    {
        var (service, provider) = CreateService();
        provider.FailRead = true;
        var readError = await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetStrict());
        Assert.Equal("read error", readError.Message);
        Assert.Equal(0, service.Calls);

        provider.FailRead = false;
        provider.FailWrite = true;
        var writeError = await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetStrict());
        Assert.Equal("write error", writeError.Message);
        Assert.Equal(1, service.Calls);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancellation_is_not_suppressed(bool cancelRead)
    {
        var (service, provider) = CreateService();
        provider.CancelRead = cancelRead;
        provider.CancelWrite = !cancelRead;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.Get());
        Assert.Equal(cancelRead ? 0 : 1, service.Calls);
    }

    [Fact]
    public async Task Business_cancellation_is_not_suppressed()
    {
        var (service, provider) = CreateService();
        service.CancelBusiness = true;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.Get());
        Assert.Equal(1, service.Calls);
        Assert.Equal(0, provider.Writes);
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
        public string? Cached { get; set; }
        public bool FailRead { get; set; }
        public bool FailWrite { get; set; }
        public bool CancelRead { get; set; }
        public bool CancelWrite { get; set; }
        public int Reads { get; private set; }
        public int Writes { get; private set; }
        public TaskCompletionSource<CacheValue<string?>>? ReadGate { get; set; }
        public TaskCompletionSource? WriteGate { get; set; }
        public TaskCompletionSource WriteStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case nameof(ICacheProvider.GetAsync):
                    Reads++;
                    if (CancelRead)
                    {
                        return Task.FromCanceled<CacheValue<string?>>(new CancellationToken(true));
                    }
                    if (FailRead)
                    {
                        return Task.FromException<CacheValue<string?>>(new InvalidOperationException("read error"));
                    }
                    return ReadGate?.Task ?? Task.FromResult(new CacheValue<string?>(Cached, Hit));
                case nameof(ICacheProvider.SetAsync):
                    Writes++;
                    WriteStarted.TrySetResult();
                    if (CancelWrite)
                    {
                        return Task.FromCanceled(new CancellationToken(true));
                    }
                    return FailWrite ? Task.FromException(new InvalidOperationException("write error")) : WriteGate?.Task ?? Task.CompletedTask;
                default:
                    throw new NotSupportedException(targetMethod?.Name);
            }
        }
    }

    public class CachedService
    {
        public int Calls { get; private set; }
        public bool ReturnNull { get; set; }
        public bool FailBusiness { get; set; }
        public bool CancelBusiness { get; set; }

        [CachingAble]
        public virtual Task<string?> Get() => Execute();

        [CachingAble(IsHighAvailability = false)]
        public virtual Task<string?> GetStrict() => Execute();

        private async Task<string?> Execute()
        {
            await Task.Yield();
            Calls++;
            if (CancelBusiness)
            {
                throw new OperationCanceledException();
            }
            if (FailBusiness)
            {
                throw new InvalidOperationException("business error");
            }
            return ReturnNull ? null : "business";
        }
    }
}
