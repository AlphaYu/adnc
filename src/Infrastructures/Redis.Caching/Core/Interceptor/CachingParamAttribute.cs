namespace Adnc.Infra.Redis.Caching.Core.Interceptor;

/// <summary>
/// Marks a method parameter for inclusion when generating a cache key.
/// </summary>
/// <remarks>
/// When no parameters are marked, all arguments are used. An explicitly configured
/// cache key does not require key generation from arguments.
/// </remarks>
[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
public class CachingParamAttribute : Attribute
{
    public CachingParamAttribute()
    {
    }
}
