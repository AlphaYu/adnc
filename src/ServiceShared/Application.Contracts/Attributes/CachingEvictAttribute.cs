namespace Adnc.Shared.Application.Contracts.Attributes;

/// <summary>
/// Removes the specified cache keys after the method completes successfully.
/// </summary>
/// <remarks>
/// Before the method runs, the interceptor sets a short expiration on the target keys.
/// The inherited cache key prefix generates exact keys from the method arguments;
/// it does not remove every key with that prefix.
/// A method cannot use this attribute together with <see cref="CachingAbleAttribute"/>.
/// The interceptor throws <see cref="InvalidOperationException"/> if both are present.
/// </remarks>
[AttributeUsage(AttributeTargets.Method, Inherited = true)]
public class CachingEvictAttribute : CachingInterceptorAttribute
{
    /// <summary>
    /// Gets or sets additional exact cache keys to remove.
    /// </summary>
    public string[] CacheKeys { get; set; } = [];
}
