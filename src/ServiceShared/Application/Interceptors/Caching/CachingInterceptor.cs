using Castle.DynamicProxy;

namespace Adnc.Shared.Application.Interceptors;

/// <summary>
/// caching interceptor
/// </summary>
public class CachingInterceptor(CachingAsyncInterceptor cachingAsyncInterceptor) : IInterceptor
{
    public void Intercept(IInvocation invocation)
    {
        cachingAsyncInterceptor.ToInterceptor().Intercept(invocation);
    }
}
