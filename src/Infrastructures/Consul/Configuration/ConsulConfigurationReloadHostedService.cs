namespace Adnc.Infra.Consul.Configuration;

public sealed class ConsulConfigurationReloadHostedService(
    IConfiguration configuration,
    ILogger<ConsulConfigurationReloadHostedService> logger) : BackgroundService
{
    private static readonly TimeSpan InitialRetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MaximumRetryDelay = TimeSpan.FromSeconds(60);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (configuration is not IConfigurationRoot configurationRoot)
        {
            throw new InvalidOperationException("Consul configuration reload requires an IConfigurationRoot.");
        }

        var providers = configurationRoot.Providers
            .OfType<DefaultConsulConfigurationProvider>()
            .Where(provider => provider.ReloadOnChanges);

        await Task.WhenAll(providers.Select(provider => WatchAsync(provider, stoppingToken)));
    }

    private async Task WatchAsync(DefaultConsulConfigurationProvider provider, CancellationToken stoppingToken)
    {
        var retryDelay = InitialRetryDelay;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await provider.ReloadIfChangedAsync(stoppingToken);
                retryDelay = InitialRetryDelay;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Consul configuration reload failed for {keyPath}. Retrying in {retryDelay}.", provider.KeyPath, retryDelay);
                try
                {
                    await Task.Delay(retryDelay, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                retryDelay = TimeSpan.FromSeconds(Math.Min(
                    retryDelay.TotalSeconds * 2,
                    MaximumRetryDelay.TotalSeconds));
            }
        }
    }
}
