using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Adnc.Infra.Consul.Configuration;
using Consul;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace Adnc.Infra.Consul.UnitTests;

public sealed class ConfigurationReloadTests
{
    [Fact]
    public async Task Each_source_continues_watching_while_another_query_is_blocked()
    {
        using var handler = new ConsulHandler();
        using var httpClient = new HttpClient(handler);
        using var client = CreateClient(httpClient);
        var configuration = CreateConfiguration(client, "a", "b");
        using var service = CreateService(configuration);
        await service.StartAsync(CancellationToken.None);
        try
        {
            var firstA = await handler.NextAsync("a");
            var firstB = await handler.NextAsync("b");
            var reloadToken = configuration.GetReloadToken();
            firstA.Respond("a", 2, """{"a":"second"}""");

            var secondA = await handler.NextAsync("a");
            Assert.Equal(2UL, secondA.Index);
            Assert.Equal("second", configuration["a"]);
            Assert.True(reloadToken.HasChanged);
            secondA.Respond("a", 3, """{"a":"third"}""");

            var thirdA = await handler.NextAsync("a");
            Assert.Equal(3UL, thirdA.Index);
            Assert.Equal("third", configuration["a"]);
            Assert.False(firstB.IsCompleted);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Invalid_json_keeps_last_good_value_and_retries_from_last_good_index()
    {
        using var handler = new ConsulHandler();
        using var httpClient = new HttpClient(handler);
        using var client = CreateClient(httpClient);
        var configuration = CreateConfiguration(client, "a");
        using var service = CreateService(configuration);
        await service.StartAsync(CancellationToken.None);
        try
        {
            var first = await handler.NextAsync("a");
            var reloadToken = configuration.GetReloadToken();
            first.Respond("a", 2, "{");

            var retry = await handler.NextAsync("a", 8);
            Assert.Equal(1UL, retry.Index);
            Assert.Equal("initial", configuration["a"]);
            Assert.False(reloadToken.HasChanged);
            retry.Respond("a", 3, """{"a":"fixed"}""");

            var next = await handler.NextAsync("a");
            Assert.Equal(3UL, next.Index);
            Assert.Equal("fixed", configuration["a"]);
            Assert.True(reloadToken.HasChanged);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Failed_query_retries_without_waiting_for_other_sources()
    {
        using var handler = new ConsulHandler();
        using var httpClient = new HttpClient(handler);
        using var client = CreateClient(httpClient);
        var configuration = CreateConfiguration(client, "a", "b");
        using var service = CreateService(configuration);
        await service.StartAsync(CancellationToken.None);
        try
        {
            var firstA = await handler.NextAsync("a");
            var firstB = await handler.NextAsync("b");
            firstA.Fail();

            var retry = await handler.NextAsync("a", 8);
            Assert.Equal(1UL, retry.Index);
            Assert.False(firstB.IsCompleted);
            retry.Respond("a", 2, """{"a":"recovered"}""");

            var next = await handler.NextAsync("a");
            Assert.Equal(2UL, next.Index);
            Assert.Equal("recovered", configuration["a"]);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
        }
    }

    [Fact]
    public async Task Sources_without_reload_enabled_are_not_watched()
    {
        using var handler = new ConsulHandler();
        using var httpClient = new HttpClient(handler);
        using var client = CreateClient(httpClient);
        var configuration = new ConfigurationBuilder()
            .Add(new DefaultConsulConfigurationSource(client, "a", false))
            .Build();
        using var service = CreateService(configuration);
        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        Assert.False(handler.HasRequest("a"));
    }

    private static ConsulClient CreateClient(HttpClient httpClient)
    {
        httpClient.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        httpClient.Timeout = TimeSpan.FromMinutes(15);
        return new(new ConsulClientConfiguration { Address = new Uri("http://consul.test") }, httpClient);
    }

    private static IConfigurationRoot CreateConfiguration(ConsulClient client, params string[] keys)
    {
        var builder = new ConfigurationBuilder();
        foreach (var key in keys)
        {
            builder.Add(new DefaultConsulConfigurationSource(client, key, true));
        }
        return builder.Build();
    }

    private static ConsulConfigurationReloadHostedService CreateService(IConfiguration configuration)
        => new(configuration, NullLogger<ConsulConfigurationReloadHostedService>.Instance);

    private sealed class ConsulHandler : HttpMessageHandler
    {
        private readonly ConcurrentDictionary<string, Channel<PendingRequest>> _requests = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            var key = uri.AbsolutePath.Split('/').Last();
            var indexParameter = uri.Query.TrimStart('?').Split('&')
                .FirstOrDefault(part => part.StartsWith("index=", StringComparison.OrdinalIgnoreCase));
            if (indexParameter is null)
            {
                return CreateResponse(key, 1, $$"""{"{{key}}":"initial"}""");
            }

            var pending = new PendingRequest(ulong.Parse(indexParameter["index=".Length..]));
            await _requests.GetOrAdd(key, _ => Channel.CreateUnbounded<PendingRequest>())
                .Writer.WriteAsync(pending, cancellationToken);
            return await pending.Response.Task.WaitAsync(cancellationToken);
        }

        public async Task<PendingRequest> NextAsync(string key, int timeoutSeconds = 3)
            => await _requests.GetOrAdd(key, _ => Channel.CreateUnbounded<PendingRequest>())
                .Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(timeoutSeconds));

        public bool HasRequest(string key)
            => _requests.TryGetValue(key, out var requests) && requests.Reader.TryPeek(out _);
    }

    private sealed class PendingRequest(ulong index)
    {
        public ulong Index { get; } = index;
        public TaskCompletionSource<HttpResponseMessage> Response { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool IsCompleted => Response.Task.IsCompleted;

        public void Respond(string key, ulong index, string json) => Response.SetResult(CreateResponse(key, index, json));
        public void Fail() => Response.SetException(new HttpRequestException("Simulated connection failure"));
    }

    private static HttpResponseMessage CreateResponse(string key, ulong index, string json)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(new[]
            {
                new { Key = key, Value = Convert.ToBase64String(Encoding.UTF8.GetBytes(json)), ModifyIndex = index }
            }), Encoding.UTF8, "application/json")
        };
        response.Headers.Add("X-Consul-Index", index.ToString());
        return response;
    }
}
