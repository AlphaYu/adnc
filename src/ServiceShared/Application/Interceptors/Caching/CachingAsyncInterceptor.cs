using Adnc.Infra.Redis.Caching;
using Adnc.Infra.Redis.Caching.Core;
using Castle.DynamicProxy;
using StackExchange.Redis;

namespace Adnc.Shared.Application.Interceptors;

/// <summary>
/// caching async interceptor
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="T:Adnc.Infa.Caching.CachingAsyncInterceptor"/> class.
/// </remarks>
/// <param name="cacheProvider">Cache provider .</param>
/// <param name="keyGenerator">Key generator.</param>
/// <param name="logger">Logger.</param>
public sealed class CachingAsyncInterceptor(ICacheProvider cacheProvider, ICachingKeyGenerator keyGenerator, ILogger<CachingAsyncInterceptor>? logger = null) : IAsyncInterceptor
{
    /// <summary>
    /// Synchronous interceptor
    /// </summary>
    /// <param name="invocation"></param>
    public void InterceptSynchronous(IInvocation invocation)
    {
        var attribute = GetAttribute(invocation);
        if (attribute == null)
        {
            invocation.Proceed();
        }
        else
        {
            InternalInterceptSynchronous(invocation, attribute);
        }
    }

    /// <summary>
    /// Async interceptor — no return value
    /// </summary>
    /// <param name="invocation"></param>
    public void InterceptAsynchronous(IInvocation invocation)
    {
        var attribute = GetAttribute(invocation);

        invocation.ReturnValue = attribute == null
                                 ? InternalInterceptAsynchronousWithOutCaching(invocation)
                                 : InternalInterceptAsynchronous(invocation, attribute)
                                 ;
    }

    /// <summary>
    /// Async interceptor — with return value
    /// </summary>
    /// <typeparam name="TResult"></typeparam>
    /// <param name="invocation"></param>
    public void InterceptAsynchronous<TResult>(IInvocation invocation)
    {
        var attribute = GetAttribute(invocation);

        invocation.ReturnValue = attribute == null
           ? InternalInterceptAsynchronousWithOutCaching<TResult>(invocation)
            : InternalInterceptAsynchronous<TResult>(invocation, attribute)
            ;
    }

    private void InternalInterceptSynchronous(IInvocation invocation, CachingInterceptorAttribute attribute)
    {
        var methodInfo = invocation.Method ?? invocation.MethodInvocationTarget;
        if (attribute is CachingAbleAttribute ableAttribute)
        {
            if (methodInfo.ReturnType == typeof(void))
            {
                invocation.Proceed();
                return;
            }

            var cacheKey = string.IsNullOrEmpty(attribute.CacheKey)
             ? keyGenerator.GetCacheKey(methodInfo, invocation.Arguments, attribute.CacheKeyPrefix)
             : attribute.CacheKey
             ;

            try
            {
                var cacheValue = cacheProvider.Get(cacheKey, methodInfo.ReturnType);
                if (cacheValue.HasValue)
                {
                    invocation.ReturnValue = cacheValue.Value;
                    return;
                }
            }
            catch (Exception ex) when (attribute.IsHighAvailability && IsTransientCacheException(ex))
            {
                logger?.LogError(ex, "Cache provider get error.");
            }

            invocation.Proceed();
            if (!string.IsNullOrWhiteSpace(cacheKey) && invocation.ReturnValue != null)
            {
                try
                {
                    cacheProvider.Set(cacheKey, invocation.ReturnValue, TimeSpan.FromSeconds(ableAttribute.Expiration));
                }
                catch (Exception ex) when (attribute.IsHighAvailability && IsTransientCacheException(ex))
                {
                    logger?.LogError(ex, "Cache provider set error.");
                }
            }
            return;
        }

        if (attribute is CachingEvictAttribute evictAttribute)
        {
            var cacheKeys = GetEvictionKeys(invocation, evictAttribute);
            var expireDt = PrepareEviction(cacheKeys, evictAttribute);
            invocation.Proceed();
            CompleteEviction(cacheKeys, expireDt, evictAttribute);
        }
    }

    private async Task InternalInterceptAsynchronous(IInvocation invocation, CachingInterceptorAttribute attribute)
    {
        if (attribute is CachingAbleAttribute ableAttribute)
        {
            invocation.Proceed();
            var task = (Task)invocation.ReturnValue;
            await task;
            return;
        }

        if (attribute is CachingEvictAttribute evictAttribute)
        {
            var proceed = invocation.CaptureProceedInfo();
            var cacheKeys = GetEvictionKeys(invocation, evictAttribute);
            var expireDt = await PrepareEvictionAsync(cacheKeys, evictAttribute);
            proceed.Invoke();
            var task = (Task)invocation.ReturnValue;
            await task;
            await CompleteEvictionAsync(cacheKeys, expireDt, evictAttribute);
        }
    }

    private static async Task InternalInterceptAsynchronousWithOutCaching(IInvocation invocation)
    {
        invocation.Proceed();
        var task = (Task)invocation.ReturnValue;
        await task;
    }

    private async Task<TResult?> InternalInterceptAsynchronous<TResult>(IInvocation invocation, CachingInterceptorAttribute attribute)
    {
        TResult? result = default;
        var methodInfo = invocation.Method ?? invocation.MethodInvocationTarget;

        if (attribute is CachingAbleAttribute ableAttribute)
        {
            var proceed = invocation.CaptureProceedInfo();
            var cacheKey = string.IsNullOrEmpty(attribute.CacheKey)
                 ? keyGenerator.GetCacheKey(methodInfo, invocation.Arguments, attribute.CacheKeyPrefix)
                 : attribute.CacheKey
                 ;
            try
            {
                var cacheValue = await cacheProvider.GetAsync<TResult>(cacheKey);
                if (cacheValue.HasValue)
                {
                    return cacheValue.Value;
                }
            }
            catch (Exception ex) when (attribute.IsHighAvailability && ex is not OperationCanceledException && IsTransientCacheException(ex))
            {
                logger?.LogError(ex, "Cache provider get error.");
            }

            proceed.Invoke();
            var task = (Task<TResult>)invocation.ReturnValue;
            var dbValue = await task;
            if (!string.IsNullOrWhiteSpace(cacheKey) && dbValue != null)
            {
                try
                {
                    await cacheProvider.SetAsync(cacheKey, dbValue, TimeSpan.FromSeconds(ableAttribute.Expiration));
                }
                catch (Exception ex) when (attribute.IsHighAvailability && ex is not OperationCanceledException && IsTransientCacheException(ex))
                {
                    logger?.LogError(ex, "Cache provider set error.");
                }
            }

            return dbValue;
        }

        if (attribute is CachingEvictAttribute evictAttribute)
        {
            var proceed = invocation.CaptureProceedInfo();
            var cacheKeys = GetEvictionKeys(invocation, evictAttribute);
            var expireDt = await PrepareEvictionAsync(cacheKeys, evictAttribute);
            proceed.Invoke();
            var task = (Task<TResult>)invocation.ReturnValue;
            result = await task;
            await CompleteEvictionAsync(cacheKeys, expireDt, evictAttribute);

            return result;
        }

        return result;
    }

    private static async Task<TResult?> InternalInterceptAsynchronousWithOutCaching<TResult>(IInvocation invocation)
    {
        invocation.Proceed();
        var task = (Task<TResult>)invocation.ReturnValue;
        var result = await task;
        return result;
    }

    private static CachingInterceptorAttribute? GetAttribute(IInvocation invocation)
    {
        var methodInfo = invocation.Method ?? invocation.MethodInvocationTarget;
        if (methodInfo.IsDefined(typeof(CachingAbleAttribute), true) && methodInfo.IsDefined(typeof(CachingEvictAttribute), true))
        {
            throw new InvalidOperationException($"Method '{methodInfo.DeclaringType?.FullName}.{methodInfo.Name}' cannot use both {nameof(CachingAbleAttribute)} and {nameof(CachingEvictAttribute)}.");
        }

        var attribute = methodInfo.GetCustomAttribute<CachingInterceptorAttribute>();
        return attribute;
    }

    private List<string> GetEvictionKeys(IInvocation invocation, CachingEvictAttribute attribute)
    {
        var serviceMethod = invocation.Method ?? invocation.MethodInvocationTarget;
        var needRemovedKeys = new HashSet<string>();

        if (!string.IsNullOrEmpty(attribute.CacheKey))
        {
            needRemovedKeys.Add(attribute.CacheKey);
        }

        if (attribute.CacheKeys?.Length > 0)
        {
            needRemovedKeys.UnionWith(attribute.CacheKeys);
        }

        if (!string.IsNullOrWhiteSpace(attribute.CacheKeyPrefix))
        {
            var cacheKeys = keyGenerator.GetCacheKeys(serviceMethod, invocation.Arguments, attribute.CacheKeyPrefix);
            needRemovedKeys.UnionWith(cacheKeys);
        }

        return needRemovedKeys.ToList();
    }

    private DateTime PrepareEviction(List<string> cacheKeys, CachingEvictAttribute attribute)
    {
        var keyExpireSeconds = cacheProvider.CacheOptions.Value.PollyTimeoutSeconds + 1;
        try
        {
            cacheProvider.KeyExpire(cacheKeys, keyExpireSeconds);
        }
        catch (Exception ex) when (attribute.IsHighAvailability && IsTransientCacheException(ex))
        {
            logger?.LogError(ex, "Cache expiration before eviction failed.");
        }

        return DateTime.Now.AddSeconds(keyExpireSeconds);
    }

    private async Task<DateTime> PrepareEvictionAsync(List<string> cacheKeys, CachingEvictAttribute attribute)
    {
        var keyExpireSeconds = cacheProvider.CacheOptions.Value.PollyTimeoutSeconds + 1;
        try
        {
            await cacheProvider.KeyExpireAsync(cacheKeys, keyExpireSeconds);
        }
        catch (Exception ex) when (attribute.IsHighAvailability && IsTransientCacheException(ex))
        {
            logger?.LogError(ex, "Cache expiration before eviction failed.");
        }

        return DateTime.Now.AddSeconds(keyExpireSeconds);
    }

    private void CompleteEviction(List<string> cacheKeys, DateTime expireDt, CachingEvictAttribute attribute)
    {
        var removed = false;
        try
        {
            cacheProvider.RemoveAll(cacheKeys);
            removed = true;
        }
        catch (Exception ex)
        {
            if (!IsTransientCacheException(ex) || !attribute.IsHighAvailability)
            {
                throw;
            }

            LocalVariables.Instance.Queue.Enqueue(new LocalVariables.Model(cacheKeys, expireDt));
            logger?.LogError(ex, "Cache removal failed.");
        }

        if (removed)
        {
            LocalVariables.Instance.Queue.Enqueue(new LocalVariables.Model(cacheKeys, expireDt)
            {
                NotBeforeUtc = DateTime.UtcNow.AddSeconds(1)
            });
        }
    }

    private async Task CompleteEvictionAsync(List<string> cacheKeys, DateTime expireDt, CachingEvictAttribute attribute)
    {
        var removed = false;
        try
        {
            await cacheProvider.RemoveAllAsync(cacheKeys);
            removed = true;
        }
        catch (Exception ex)
        {
            if (!IsTransientCacheException(ex) || !attribute.IsHighAvailability)
            {
                throw;
            }

            LocalVariables.Instance.Queue.Enqueue(new LocalVariables.Model(cacheKeys, expireDt));
            logger?.LogError(ex, "Cache removal failed.");
        }

        if (removed)
        {
            LocalVariables.Instance.Queue.Enqueue(new LocalVariables.Model(cacheKeys, expireDt)
            {
                NotBeforeUtc = DateTime.UtcNow.AddSeconds(1)
            });
        }
    }

    private static bool IsTransientCacheException(Exception exception)
    {
        while (exception is AggregateException { InnerExceptions.Count: 1 } aggregate)
        {
            exception = aggregate.InnerExceptions[0];
        }

        return exception is TimeoutException
            or RedisConnectionException
            or RedisTimeoutException
            or RedisServerException;
    }
}
