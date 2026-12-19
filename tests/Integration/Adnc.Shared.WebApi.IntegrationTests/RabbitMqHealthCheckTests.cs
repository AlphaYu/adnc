using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Adnc.Shared.WebApi.IntegrationTests;

public sealed class RabbitMqHealthCheckTests
{
    [Fact]
    public async Task Unreachable_broker_is_reported_as_unhealthy()
    {
        var settings = CreateSettings("127.0.0.1", "1", "guest", "guest", "/");
        using var provider = BuildServices(settings);

        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

        Assert.Equal(HealthStatus.Unhealthy, report.Status);
        Assert.NotNull(report.Entries["rabbitmq"].Exception);
    }

    [Fact]
    public void Missing_configuration_is_rejected()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var services = new ServiceCollection();

        Assert.Throws<InvalidDataException>(() =>
            services.AddHealthChecks().AddRabbitMQ(configuration.GetSection("RabbitMq")));
    }

    [RabbitMqFact]
    public async Task Real_broker_is_healthy_across_repeated_checks()
    {
        var settings = EnvironmentSettings();
        using var provider = BuildServices(settings);
        var healthChecks = provider.GetRequiredService<HealthCheckService>();

        Assert.Equal(HealthStatus.Healthy, (await healthChecks.CheckHealthAsync()).Status);
        Assert.Equal(HealthStatus.Healthy, (await healthChecks.CheckHealthAsync()).Status);
    }

    [RabbitMqFact]
    public async Task Broker_endpoint_list_is_supported()
    {
        var settings = EnvironmentSettings();
        var endpoint = $"{settings["RabbitMq:HostName"]}:{settings["RabbitMq:Port"]}";
        settings["RabbitMq:HostName"] = $"{endpoint},{endpoint}";
        using var provider = BuildServices(settings);

        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

        Assert.Equal(HealthStatus.Healthy, report.Status);
    }

    [RabbitMqFact]
    public async Task Invalid_credentials_are_reported_as_unhealthy()
    {
        var settings = EnvironmentSettings();
        settings["RabbitMq:Password"] = Guid.NewGuid().ToString("N");
        using var provider = BuildServices(settings);

        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

        Assert.Equal(HealthStatus.Unhealthy, report.Status);
        Assert.NotNull(report.Entries["rabbitmq"].Exception);
    }

    private static ServiceProvider BuildServices(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHealthChecks().AddRabbitMQ(configuration.GetSection("RabbitMq"), "adnc-health-test");
        return services.BuildServiceProvider();
    }

    private static Dictionary<string, string?> EnvironmentSettings()
        => CreateSettings(
            RequiredEnvironmentVariable("ADNC_RABBITMQ_TEST_HOST"),
            RequiredEnvironmentVariable("ADNC_RABBITMQ_TEST_PORT"),
            RequiredEnvironmentVariable("ADNC_RABBITMQ_TEST_USER"),
            RequiredEnvironmentVariable("ADNC_RABBITMQ_TEST_PASSWORD"),
            RequiredEnvironmentVariable("ADNC_RABBITMQ_TEST_VHOST"));

    private static string RequiredEnvironmentVariable(string name)
        => Environment.GetEnvironmentVariable(name) ?? throw new InvalidOperationException($"Set {name} to run RabbitMQ integration tests.");

    private static Dictionary<string, string?> CreateSettings(string host, string port, string user, string password, string vhost)
        => new()
        {
            ["RabbitMq:HostName"] = host,
            ["RabbitMq:Port"] = port,
            ["RabbitMq:UserName"] = user,
            ["RabbitMq:Password"] = password,
            ["RabbitMq:VirtualHost"] = vhost
        };
}

public sealed class RabbitMqFactAttribute : FactAttribute
{
    public RabbitMqFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ADNC_RABBITMQ_TEST_HOST")))
        {
            Skip = "Set ADNC_RABBITMQ_TEST_HOST and the other RabbitMQ test settings to run integration tests.";
        }
    }
}
