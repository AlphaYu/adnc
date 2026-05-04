using Adnc.Infra.Redis.Caching.Core.Interceptor;
using Adnc.Infra.Repository.Interceptor;
using Adnc.Infra.Repository.Interceptor.Castle;

namespace Adnc.Shared.Application.Interceptors;

public class InterceptorSelector : IInterceptorSelector
{
    public static readonly List<Type> DefaultInterceptors = [typeof(OperateLogInterceptor), typeof(CachingInterceptor), typeof(UowInterceptor)];

    public IInterceptor[] SelectInterceptors(Type type, MethodInfo method, IInterceptor[] interceptors)
    {
        var hasUnitOfWork = method.IsDefined(typeof(UnitOfWorkAttribute), true);
        var hasOperateLog = method.IsDefined(typeof(OperateLogAttribute), true);
        var hasCaching = method.IsDefined(typeof(CachingAbleAttribute), true) || method.IsDefined(typeof(CachingEvictAttribute), true) || method.IsDefined(typeof(CachingParamAttribute), true) || method.IsDefined(typeof(CachingInterceptorAttribute), true);

        var newInterceptors = interceptors.Where(i => (i is UowInterceptor && hasUnitOfWork)
                                                                                    || (i is OperateLogInterceptor && hasOperateLog)
                                                                                    || (i is CachingInterceptor && hasCaching))
                                                                                    .ToArray();

        return newInterceptors;
    }
}
