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
            .Where(provider => provider.ReloadOnChanges)
            .ToArray();

        if (providers.Length == 0)
        {
            return;
        }

        var retryDelay = InitialRetryDelay;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.WhenAll(
                    providers.Select(provider => provider.ReloadIfChangedAsync(stoppingToken)));
                retryDelay = InitialRetryDelay;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Consul configuration reload failed. Retrying in {retryDelay}.", retryDelay);
                await Task.Delay(retryDelay, stoppingToken);
                retryDelay = TimeSpan.FromSeconds(Math.Min(
                    retryDelay.TotalSeconds * 2,
                    MaximumRetryDelay.TotalSeconds));
            }
        }
    }
}
