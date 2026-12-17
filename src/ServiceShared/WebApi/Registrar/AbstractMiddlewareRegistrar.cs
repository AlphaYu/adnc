using System.Text;
using Adnc.Infra.Consul.Configuration;
using Adnc.Shared;
using Adnc.Shared.WebApi.Extensions;
using Adnc.Shared.WebApi.HealthChecks;
using Adnc.Shared.WebApi.Middleware;

namespace Adnc.Shared.WebApi.Registrar;

public abstract partial class AbstractMiddlewareRegistrar(WebApplication app)
{
    protected WebApplication App { get; init; } = app;

    /// <summary>
    /// Registers middleware.
    /// </summary>
    public abstract void UseAdnc();

    /// <summary>
    /// Registers common WebApi middleware.
    /// </summary>
    protected void UseWebApiDefault(
        Action<WebApplication>? beforeAuthentication = null,
        Action<WebApplication>? afterAuthentication = null,
        Action<WebApplication>? afterAuthorization = null,
        Action<IEndpointRouteBuilder>? endpointRoute = null)
    {
        ServiceLocator.SetProvider(App.Services);
        var environment = App.Services.GetRequiredService<IHostEnvironment>();
        var serviceInfo = App.Services.GetRequiredService<IServiceInfo>();
        var consulOptions = App.Services.GetService<IOptions<ConsulOptions>>();
        var configuration = App.Services.GetRequiredService<IConfiguration>();
        var healthCheckUrl = $"{serviceInfo.RelativeRootPath}/health-24b01005-a76a-4b3b-8fb1-5e0f2e9564fb";
        if (consulOptions is not null && consulOptions.Value.HealthCheckUrl.IsNotNullOrEmpty())
        {
            healthCheckUrl = consulOptions.Value.HealthCheckUrl;
        }
        //var defaultFilesOptions = new DefaultFilesOptions();
        //defaultFilesOptions.DefaultFileNames.Clear();
        //defaultFilesOptions.DefaultFileNames.Add("index.html");
        //App
        //    .UseDefaultFiles(defaultFilesOptions)
        //    .UseStaticFiles();
        App
            .UseCorrelationId()
            .UseStaticFiles()
            .UseRealIp(x => x.HeaderKey = "X-Forwarded-For")
            .UseCustomExceptionHandler()
            .UseCors(serviceInfo.CorsPolicy);

        if (environment.IsDevelopment())
        {
            IdentityModelEventSource.ShowPII = true;
        }

        var enableSwaggerUI = configuration.GetValue(NodeConsts.SwaggerUI_Enable, true);
        if (enableSwaggerUI)
        {
            var relativeRootPath = serviceInfo.RelativeRootPath;
            var description = serviceInfo.Description;
            var serverName = serviceInfo.ServiceName;
            var version = serviceInfo.Version;
            App
                .UseMiniProfiler()
                .UseSwagger(c =>
                {
                    c.RouteTemplate = $"/{relativeRootPath}/swagger/{{documentName}}/swagger.json";
                    c.PreSerializeFilters.Add((swaggerDoc, httpReq) =>
                    {
                        swaggerDoc.Servers = [new() { Url = $"/", Description = description }];
                    });
                })
                .UseSwaggerUI(c =>
                {
                    c.UseRequestInterceptor($$"""
                        function (request) {
                            request.headers = request.headers || {};
                            const headerName = Object.keys(request.headers).find(name => name.toLowerCase() === "{{GeneralConsts.CorrelationIdHeaderName.ToLowerInvariant()}}");
                            if (!headerName || !String(request.headers[headerName]).trim()) {
                                const correlationId = window.crypto && typeof window.crypto.randomUUID === "function"
                                    ? window.crypto.randomUUID()
                                    : Date.now().toString(36) + "-" + Math.random().toString(36).substring(2);
                                request.headers[headerName || "{{GeneralConsts.CorrelationIdHeaderName}}"] = correlationId;
                            }
                            return request;
                        }
                        """);
                    var assembly = serviceInfo.StartAssembly;
                    c.IndexStream = () =>
                    {
                        //var stream = assembly.GetManifestResourceStream($"{assembly.GetName().Name}.swagger_miniprofiler.html");
                        //return stream;
                        var miniProfiler = $"{AppContext.BaseDirectory}swagger_miniprofiler.html";
                        var text = File.ReadAllText(miniProfiler).Replace("$RELATIVEROOTPATH", relativeRootPath);
                        var byteArray = Encoding.UTF8.GetBytes(text);
                        var stream = new MemoryStream(byteArray);
                        return stream;
                    };
                    c.SwaggerEndpoint($"/{relativeRootPath}/swagger/{version}/swagger.json", $"{serverName}-{version}");
                    c.RoutePrefix = $"{relativeRootPath}";
                });
        }
        App
            .UseHealthChecks($"/{healthCheckUrl}", new HealthCheckOptions()
            {
                Predicate = _ => true,
                // This response outputs a JSON payload that contains the detailed results of all checks
                ResponseWriter = HealthCheckResponseWriter.WriteAsync
            })
            .UseRouting();

        var enableMetrics = configuration.GetValue(NodeConsts.Metrics_Enable, false);
        if (enableMetrics)
        {
            App
                .UseHttpMetrics();

            DotNetRuntimeStatsBuilder
            .Customize()
            .WithContentionStats()
            .WithGcStats()
            .WithThreadPoolStats()
            .StartCollecting();
        }

        beforeAuthentication?.Invoke(App);
        App.UseAuthentication();
        afterAuthentication?.Invoke(App);
        App.UseAuthorization();
        afterAuthorization?.Invoke(App);

        App.MapControllers().RequireAuthorization();
        if (enableMetrics)
        {
            App.MapMetrics();
        }
        endpointRoute?.Invoke(App);
    }
}
