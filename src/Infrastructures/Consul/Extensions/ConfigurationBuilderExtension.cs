using Adnc.Infra.Consul.Configuration;

namespace Microsoft.Extensions.Configuration;

public static class ConfigurationBuilderExtension
{
    public static IConfigurationBuilder AddConsulConfiguration(this IConfigurationBuilder configurationBuilder, ConsulOptions config, bool reloadOnChanges = false)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentException.ThrowIfNullOrWhiteSpace(config.ConsulUrl);
        ArgumentException.ThrowIfNullOrWhiteSpace(config.ConsulKeyPath);

        var consulClient = new ConsulClient(client =>
        {
            client.Address = new Uri(config.ConsulUrl);
            client.Token = config.Token;
        });
        var pathKeys = config.ConsulKeyPath.Split(",", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var pathKey in pathKeys)
        {
            configurationBuilder.Add(new DefaultConsulConfigurationSource(consulClient, pathKey, reloadOnChanges));
        }
        return configurationBuilder;
    }
}
