namespace Adnc.Shared.Application.Contracts.Attributes;

/// <summary>
/// Caches a method's non-null return value. The cache key is explicitly configured
/// or generated from the method and its arguments.
/// </summary>
/// <remarks>
/// Methods returning <see langword="void"/> or <see cref="Task"/> without a result are executed without caching.
/// A method cannot use this attribute together with <see cref="CachingEvictAttribute"/>.
/// The interceptor throws <see cref="InvalidOperationException"/> if both are present.
/// </remarks>
[AttributeUsage(AttributeTargets.Method, Inherited = true)]
public class CachingAbleAttribute : CachingInterceptorAttribute
{
    /// <summary>
    /// Gets or sets the cache expiration in seconds. The default is 30 seconds.
    /// </summary>
    /// <value>The expiration.</value>
    public int Expiration { get; set; } = 30;
}
