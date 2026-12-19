using System.Collections.Concurrent;
using System.Net;
using System.Threading.Channels;
using Consul;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

namespace Adnc.Infra.Consul.UnitTests;

public sealed class RegistrationTests
{
    [Fact]
    public async Task Failed_registration_is_logged_and_retried_without_blocking_startup()
    {
        using var handler = new AgentHandler();
        using var httpClient = CreateHttpClient(handler);
        using var logger = new RecordingLoggerProvider();
        using var host = CreateHost(httpClient, logger);
        host.RegisterToConsul(new Uri("http://127.0.0.1:8080"), "service-1");
        Assert.False(handler.HasRequest);

        await host.StartAsync();
        try
        {
            var first = await handler.NextAsync();
            Assert.Equal("/v1/agent/service/register", first.Path);
            Assert.True(host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStarted.IsCancellationRequested);
            first.Fail();

            var retry = await handler.NextAsync(8);
            Assert.Equal(first.Path, retry.Path);
            Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Error && entry.Message.Contains("service-1"));
            Assert.False(host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping.IsCancellationRequested);
            retry.Succeed();
            await retry.Finished.Task.WaitAsync(TimeSpan.FromSeconds(3));
        }
        finally
        {
            await host.StopAsync();
        }

        var deregistration = await handler.NextAsync();
        Assert.Equal("/v1/agent/service/deregister/service-1", deregistration.Path);
    }

    [Fact]
    public async Task Shutdown_cancels_pending_registration_before_deregistering()
    {
        using var handler = new AgentHandler();
        using var httpClient = CreateHttpClient(handler);
        using var host = CreateHost(httpClient);
        await host.StartAsync();
        host.RegisterToConsul(new Uri("http://127.0.0.1:8080"), "service-2");

        var registration = await handler.NextAsync();
        await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(3));
        var deregistration = await handler.NextAsync();

        Assert.True(registration.Finished.Task.IsCompleted);
        Assert.True(registration.WasCancelled);
        Assert.Equal("/v1/agent/service/deregister/service-2", deregistration.Path);
    }

    [Fact]
    public async Task A_retrying_registration_does_not_block_others_and_stops_promptly()
    {
        using var handler = new AgentHandler();
        using var httpClient = CreateHttpClient(handler);
        using var logger = new RecordingLoggerProvider();
        using var host = CreateHost(httpClient, logger);
        host.RegisterToConsul(new Uri("http://127.0.0.1:8080"), "service-1");
        await host.StartAsync();

        var first = await handler.NextAsync();
        first.Fail();
        await logger.ErrorLogged.Task.WaitAsync(TimeSpan.FromSeconds(3));
        host.RegisterToConsul(new Uri("http://127.0.0.1:8081"), "service-2");
        var second = await handler.NextAsync();
        second.Succeed();
        await second.Finished.Task.WaitAsync(TimeSpan.FromSeconds(3));

        await host.StopAsync().WaitAsync(TimeSpan.FromSeconds(3));
        var paths = new[] { (await handler.NextAsync()).Path, (await handler.NextAsync()).Path };
        Assert.Contains("/v1/agent/service/deregister/service-1", paths);
        Assert.Contains("/v1/agent/service/deregister/service-2", paths);
    }

    private static HttpClient CreateHttpClient(HttpMessageHandler handler)
    {
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(15) };
        client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        return client;
    }

    private static IHost CreateHost(HttpClient httpClient, ILoggerProvider? logger = null)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Consul:ConsulUrl"] = "http://consul.test",
            ["Consul:ServiceName"] = "test",
            ["Consul:HealthCheckUrl"] = "health",
            ["Consul:HealthCheckIntervalInSecond"] = "10",
            ["Consul:DeregisterCriticalServiceAfter"] = "60",
            ["Consul:Timeout"] = "5"
        }).Build();

        return new HostBuilder()
            .ConfigureLogging(logging =>
            {
                if (logger is not null)
                {
                    logging.AddProvider(logger);
                }
            })
            .ConfigureServices(services =>
            {
                services.AddConsulModule(config.GetSection("Consul"));
                services.RemoveAll<ConsulClient>();
                services.AddSingleton(new ConsulClient(
                    new ConsulClientConfiguration { Address = new Uri("http://consul.test") }, httpClient));
            })
            .Build();
    }

    private sealed class AgentHandler : HttpMessageHandler
    {
        private readonly Channel<AgentRequest> _requests = Channel.CreateUnbounded<AgentRequest>();
        public bool HasRequest => _requests.Reader.TryPeek(out _);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var pending = new AgentRequest(request.RequestUri!.AbsolutePath);
            await _requests.Writer.WriteAsync(pending, cancellationToken);
            if (pending.Path.Contains("/deregister/", StringComparison.Ordinal))
            {
                pending.Succeed();
            }

            try
            {
                return await pending.Response.Task.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                pending.WasCancelled = true;
                throw;
            }
            finally
            {
                pending.Finished.TrySetResult();
            }
        }

        public async Task<AgentRequest> NextAsync(int timeoutSeconds = 3)
            => await _requests.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(timeoutSeconds));
    }

    private sealed class AgentRequest(string path)
    {
        public string Path { get; } = path;
        public bool WasCancelled { get; set; }
        public TaskCompletionSource<HttpResponseMessage> Response { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Finished { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Succeed() => Response.TrySetResult(new HttpResponseMessage(HttpStatusCode.OK));
        public void Fail() => Response.TrySetException(new HttpRequestException("Simulated Consul failure"));
    }

    private sealed class RecordingLoggerProvider : ILoggerProvider
    {
        public ConcurrentQueue<(LogLevel Level, string Message)> Entries { get; } = new();
        public TaskCompletionSource ErrorLogged { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public ILogger CreateLogger(string categoryName) => new RecordingLogger(Entries, ErrorLogged);
        public void Dispose() { }
    }

    private sealed class RecordingLogger(ConcurrentQueue<(LogLevel Level, string Message)> entries, TaskCompletionSource errorLogged) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            entries.Enqueue((logLevel, formatter(state, exception)));
            if (logLevel == LogLevel.Error)
            {
                errorLogged.TrySetResult();
            }
        }
    }
}
