using System.Collections.Concurrent;
using System.Threading.Channels;
using Adnc.Infra.Consul.Configuration;

namespace Adnc.Infra.Consul.Registrar;

public sealed class RegistrationProvider(IOptions<ConsulOptions> consulOption, ConsulClient consulClient, IHostApplicationLifetime hostApplicationLifetime, ILogger<RegistrationProvider> logger)
    : BackgroundService, IHostedLifecycleService
{
    private static readonly TimeSpan InitialRetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MaximumRetryDelay = TimeSpan.FromSeconds(60);
    private readonly Channel<AgentServiceRegistration> _registrations = Channel.CreateUnbounded<AgentServiceRegistration>();
    private readonly ConcurrentBag<AgentServiceRegistration> _attemptedRegistrations = [];
    private readonly object _stopLock = new();
    private Task? _stopTask;

    public void Register(Uri serviceUri, string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(serviceUri);

        var instance = GetAgentServiceRegistration(serviceUri, serviceId);
        Register(instance);
    }

    public void Register(AgentServiceRegistration instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        CheckConfig();
        string? protocol = null;
        instance.Meta?.TryGetValue("Protocol", out protocol);
        var address = instance.Address;
        var port = instance.Port;
        logger.LogInformation("register to consul ({protocol}://{address}:{port})", protocol, address, port);
        if (!_registrations.Writer.TryWrite(instance))
        {
            throw new InvalidOperationException("Consul registration has already stopped.");
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var startedRegistration = hostApplicationLifetime.ApplicationStarted.Register(() => started.TrySetResult());
        var tasks = new List<Task>();
        try
        {
            await started.Task.WaitAsync(stoppingToken);
            await foreach (var instance in _registrations.Reader.ReadAllAsync(stoppingToken))
            {
                tasks.Add(RegisterAsync(instance, stoppingToken));
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            await Task.WhenAll(tasks);
        }
    }

    private async Task RegisterAsync(AgentServiceRegistration instance, CancellationToken stoppingToken)
    {
        var retryDelay = InitialRetryDelay;
        _attemptedRegistrations.Add(instance);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await consulClient.Agent.ServiceRegister(instance, stoppingToken);
                logger.LogInformation("Registered service {serviceId} with Consul.", instance.ID);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Consul registration failed for {serviceId}. Retrying in {retryDelay}.", instance.ID, retryDelay);
            }

            try
            {
                await Task.Delay(retryDelay, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            retryDelay = TimeSpan.FromSeconds(Math.Min(retryDelay.TotalSeconds * 2, MaximumRetryDelay.TotalSeconds));
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        lock (_stopLock)
        {
            return _stopTask ??= StopRegistrationAsync(cancellationToken);
        }
    }

    private async Task StopRegistrationAsync(CancellationToken cancellationToken)
    {
        _registrations.Writer.TryComplete();
        await base.StopAsync(cancellationToken);
        if (ExecuteTask is { IsCompleted: false })
        {
            logger.LogWarning("Consul registration did not stop before the shutdown timeout; deregistration was skipped.");
            return;
        }

        foreach (var instance in _attemptedRegistrations)
        {
            try
            {
                await consulClient.Agent.ServiceDeregister(instance.ID, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Consul deregistration failed for {serviceId}.", instance.ID);
            }
        }
    }

    Task IHostedLifecycleService.StartingAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    Task IHostedLifecycleService.StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    Task IHostedLifecycleService.StoppingAsync(CancellationToken cancellationToken) => StopAsync(cancellationToken);
    Task IHostedLifecycleService.StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// get all ip address
    /// </summary>
    public List<string> GetServerIpAddress()
    => System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                                       .Select(p => p.GetIPProperties())
                                       .SelectMany(p => p.UnicastAddresses)
                                       .Where(p => p.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !IPAddress.IsLoopback(p.Address))
                                       .Select(p => p.Address.ToString()).ToList();

    /// <summary>
    /// get all ip address
    /// </summary>
    /// <param name="netType">"InterNetwork":ipv4，"InterNetworkV6":ipv6</param>
    public List<string> GetLocalIpAddress(string netType)
    {
        var hostName = Dns.GetHostName();
        var addresses = Dns.GetHostAddresses(hostName);

        var IPList = new List<string>();
        if (netType == string.Empty)
        {
            for (var i = 0; i < addresses.Length; i++)
            {
                IPList.Add(addresses[i].ToString());
            }
        }
        else
        {
            //AddressFamily.InterNetwork = IPv4,
            //AddressFamily.InterNetworkV6= IPv6
            for (var i = 0; i < addresses.Length; i++)
            {
                if (addresses[i].AddressFamily.ToString() == netType)
                {
                    IPList.Add(addresses[i].ToString());
                }
            }
        }
        return IPList;
    }

    private AgentServiceRegistration GetAgentServiceRegistration(Uri serviceAddress, string? serviceId = null)
    {
        ArgumentNullException.ThrowIfNull(serviceAddress);

        var protocol = serviceAddress.Scheme;
        var host = serviceAddress.Host;
        var port = serviceAddress.Port;
        var registrationInstance = new AgentServiceRegistration()
        {
            ID = serviceId ?? $"{consulOption.Value.ServiceName}-{DateTime.Now.GetTotalMilliseconds()}",
            Name = consulOption.Value.ServiceName,
            Address = host,
            Port = port,
            Meta = new Dictionary<string, string>() { ["Protocol"] = protocol },
            Tags = consulOption.Value.ServerTags,
            Check = new AgentServiceCheck
            {
                // How long after service stops before deregistration
                DeregisterCriticalServiceAfter = TimeSpan.FromSeconds(consulOption.Value.DeregisterCriticalServiceAfter),
                // Health check interval / heartbeat interval
                Interval = TimeSpan.FromSeconds(consulOption.Value.HealthCheckIntervalInSecond),
                // Health check endpoint
                HTTP = $"{protocol}://{host}:{port}/{consulOption.Value.HealthCheckUrl}",
                // Timeout
                Timeout = TimeSpan.FromSeconds(consulOption.Value.Timeout),
            }
        };
        return registrationInstance;
    }

    private void CheckConfig()
    {
        if (string.IsNullOrEmpty(consulOption.Value.ConsulUrl))
        {
            throw new ArgumentException(nameof(consulOption.Value.ConsulUrl));
        }

        if (string.IsNullOrEmpty(consulOption.Value.ServiceName))
        {
            throw new ArgumentException(nameof(consulOption.Value.ServiceName));
        }

        if (string.IsNullOrEmpty(consulOption.Value.HealthCheckUrl))
        {
            throw new ArgumentException(nameof(consulOption.Value.HealthCheckUrl));
        }

        if (consulOption.Value.HealthCheckIntervalInSecond <= 0)
        {
            throw new ArgumentException(nameof(consulOption.Value.HealthCheckIntervalInSecond));
        }

        if (consulOption.Value.DeregisterCriticalServiceAfter <= 0)
        {
            throw new ArgumentException(nameof(consulOption.Value.DeregisterCriticalServiceAfter));
        }

        if (consulOption.Value.Timeout <= 0)
        {
            throw new ArgumentException(nameof(consulOption.Value.Timeout));
        }
    }
}
