using Adnc.Shared.WebApi.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Adnc.Shared.WebApi.IntegrationTests;

public sealed class HealthCheckTests
{
    [Theory]
    [InlineData("mysql")]
    [InlineData("sqlserver")]
    [InlineData("redis")]
    public async Task Unreachable_dependency_is_unhealthy(string name)
    {
        using var provider = CreateProvider(
            "Server=127.0.0.1;Port=1;User ID=test;Password=test;Connection Timeout=1",
            "Server=127.0.0.1,1;User ID=test;Password=test;Connect Timeout=1;Encrypt=False",
            "127.0.0.1:1,connectTimeout=1000,connectRetry=0,abortConnect=true");

        var report = await provider.GetRequiredService<HealthCheckService>()
            .CheckHealthAsync(registration => registration.Name == name);

        Assert.Equal(HealthStatus.Unhealthy, report.Status);
        Assert.NotNull(report.Entries[name].Exception);
    }

    [Theory]
    [InlineData("mysql")]
    [InlineData("sqlserver")]
    [InlineData("redis")]
    public async Task Cancellation_is_propagated(string name)
    {
        using var provider = CreateProvider(
            "Server=127.0.0.1;Port=1",
            "Server=127.0.0.1,1;Encrypt=False",
            "127.0.0.1:1");
        var registration = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>()
            .Value.Registrations.Single(x => x.Name == name);
        var check = registration.Factory(provider);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            check.CheckHealthAsync(new HealthCheckContext { Registration = registration }, cancellation.Token));
    }

    [EnvironmentFact("ADNC_MYSQL_TEST_CONNECTION_STRING")]
    public async Task Real_mysql_is_healthy()
    {
        using var provider = CreateProvider(
            Environment.GetEnvironmentVariable("ADNC_MYSQL_TEST_CONNECTION_STRING")!,
            "Server=127.0.0.1,1",
            "127.0.0.1:1");
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(x => x.Name == "mysql");
        Assert.Equal(HealthStatus.Healthy, report.Status);
    }

    [EnvironmentFact("ADNC_REDIS_TEST_CONNECTION_STRING")]
    public async Task Real_redis_is_healthy()
    {
        using var provider = CreateProvider(
            "Server=127.0.0.1;Port=1",
            "Server=127.0.0.1,1",
            Environment.GetEnvironmentVariable("ADNC_REDIS_TEST_CONNECTION_STRING")!);
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(x => x.Name == "redis");
        Assert.Equal(HealthStatus.Healthy, report.Status);
    }

    [EnvironmentFact("ADNC_SQLSERVER_TEST_CONNECTION_STRING")]
    public async Task Real_sql_server_is_healthy()
    {
        using var provider = CreateProvider(
            "Server=127.0.0.1;Port=1",
            Environment.GetEnvironmentVariable("ADNC_SQLSERVER_TEST_CONNECTION_STRING")!,
            "127.0.0.1:1");
        var report = await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync(x => x.Name == "sqlserver");
        Assert.Equal(HealthStatus.Healthy, report.Status);
    }

    [Fact]
    public async Task Response_matches_existing_health_checks_ui_json_contract()
    {
        var entry = new HealthReportEntry(HealthStatus.Unhealthy, null, TimeSpan.FromSeconds(1),
            new InvalidOperationException("test failure"), new Dictionary<string, object> { ["Value"] = 42 },
            ["tag"]);
        var report = new HealthReport(new Dictionary<string, HealthReportEntry> { ["check"] = entry }, TimeSpan.FromSeconds(2));
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await HealthCheckResponseWriter.WriteAsync(context, report);

        context.Response.Body.Position = 0;
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.Equal("application/json", context.Response.ContentType);
        Assert.Equal("""{"status":"Unhealthy","totalDuration":"00:00:02","entries":{"check":{"data":{"Value":42},"description":"test failure","duration":"00:00:01","exception":"test failure","status":"Unhealthy","tags":["tag"]}}}""", json);
    }

    [Fact]
    public async Task Healthy_response_omits_null_description_and_exception()
    {
        var entry = new HealthReportEntry(HealthStatus.Healthy, null, TimeSpan.Zero, null, new Dictionary<string, object>(), []);
        var report = new HealthReport(new Dictionary<string, HealthReportEntry> { ["ok"] = entry }, TimeSpan.Zero);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await HealthCheckResponseWriter.WriteAsync(context, report);

        context.Response.Body.Position = 0;
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.Equal("""{"status":"Healthy","totalDuration":"00:00:00","entries":{"ok":{"data":{},"duration":"00:00:00","status":"Healthy","tags":[]}}}""", json);
    }

    [Fact]
    public async Task Health_check_middleware_preserves_unhealthy_http_status_and_json()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHealthChecks().AddCheck("broken", () => HealthCheckResult.Unhealthy("failure"));
        using var provider = services.BuildServiceProvider();
        var middleware = new HealthCheckMiddleware(
            _ => Task.CompletedTask,
            Options.Create(new HealthCheckOptions { ResponseWriter = HealthCheckResponseWriter.WriteAsync }),
            provider.GetRequiredService<HealthCheckService>());
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.Response.StatusCode);
        Assert.Equal("application/json", context.Response.ContentType);
        context.Response.Body.Position = 0;
        using var json = await System.Text.Json.JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("Unhealthy", json.RootElement.GetProperty("status").GetString());
        Assert.Equal("failure", json.RootElement.GetProperty("entries").GetProperty("broken").GetProperty("description").GetString());
    }

    private static ServiceProvider CreateProvider(string mysql, string sqlServer, string redis)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Mysql:ConnectionString"] = mysql,
            ["Redis:Dbconfig:ConnectionString"] = redis
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHealthChecks()
            .AddMySql(config.GetSection("Mysql"))
            .AddRedis(config.GetSection("Redis"))
            .AddSqlServer(sqlServer);
        return services.BuildServiceProvider();
    }
}

public sealed class EnvironmentFactAttribute : FactAttribute
{
    public EnvironmentFactAttribute(string variable)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable)))
        {
            Skip = $"Set {variable} to run this integration test.";
        }
    }
}
