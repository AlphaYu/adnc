namespace Adnc.Infra.Core.DependencyInjection;

/// <summary>
/// Provides access to the root scope IServiceProvider instance
/// </summary>
public static class ServiceLocator
{
    private static IServiceProvider? _provider;

    static ServiceLocator()
    {
    }

    /// <summary>
    /// Sets the IServiceProvider instance
    /// </summary>
    /// <param name="provider"></param>
    /// <exception cref="InvalidOperationException">Thrown if Provider is already set.</exception>
    /// <exception cref="ArgumentNullException">Thrown if value is null when setting Provider.</exception>
    public static void SetProvider(IServiceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider, nameof(provider));

        if (Interlocked.CompareExchange(ref _provider, provider, null) is not null)
        {
            throw new InvalidOperationException($"{nameof(_provider)} is already set.");
        }
    }

    /// <summary>
    /// Gets the IServiceProvider instance
    /// </summary>
    /// <returns>The IServiceProvider instance</returns>
    /// <exception cref="InvalidOperationException">Thrown if Provider is not set.</exception>
    public static IServiceProvider GetProvider()
    {
        var provider = Volatile.Read(ref _provider);
        if (provider is null)
        {
            throw new InvalidOperationException($"{nameof(_provider)} is not set.");
        }

        return provider;
    }

    /// <summary>
    /// Checks if the IServiceProvider instance is set
    /// </summary>
    /// <returns>True if the IServiceProvider instance is set; otherwise, false.</returns>
    public static bool HasProvider() => Volatile.Read(ref _provider) is not null;
}
