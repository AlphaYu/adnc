using Adnc.Gateway.Ocelot.Identity;
using Microsoft.AspNetCore.Cors.Infrastructure;
using NLog;
using NLog.Web;
using Ocelot.DependencyInjection;
using Ocelot.Discovery.Consul;
using Ocelot.Middleware;
using Ocelot.QualityOfService.Polly;

namespace Adnc.Gateway.Ocelot;

public class Program
{
    private const string CorsPolicyName = "default";

    public static async Task Main(string[] args)
    {
        try
        {
            var builder = WebApplication.CreateBuilder(args);
            var logContainer = builder.Configuration.GetValue<string>("Logging:LogContainer") ?? "console";
            builder.Logging.ClearProviders();
            builder.Host.UseNLog();
            LogManager.Setup().LoadConfigurationFromFile($"{AppContext.BaseDirectory}/NLog/nlog-{logContainer}.config");

            var configuration = builder.Configuration;
            var services = builder.Services;

            var configurationType = configuration.GetValue<string>("ConfigurationType") ?? "File";
            if (configurationType == "File")
            {
                configuration.AddJsonFile("Config/ocelot.direct.json", optional: true, reloadOnChange: true);
            }
            else if (configurationType != "Consul")
            {
                throw new ArgumentException("ConfigurationType is invalid");
            }

            // Register gateway services.
            const string authenticationProviderKey = "mgmt";

            services
                .AddAuthentication()
                .AddJwtBearer(authenticationProviderKey, options =>
                {
                    var jwtOptions = configuration.GetSection("JWT").Get<JWTOptions>();
                    if (jwtOptions is not null)
                    {
                        options.TokenValidationParameters = JwtSecurityTokenHandlerExtension.GenarateTokenValidationParameters(jwtOptions);
                    }
                });

            var corsHosts = configuration.GetValue<string>("CorsHosts") ?? string.Empty;
            Action<CorsPolicyBuilder> corsPolicyAction = policy => policy.AllowAnyHeader().AllowAnyMethod();
            if (corsHosts == "*")
            {
                corsPolicyAction += policy => policy.SetIsOriginAllowed(_ => true);
            }
            else
            {
                corsPolicyAction += policy => policy.WithOrigins(corsHosts.Split(','));
            }

            var ocelotBuilder = services
                .AddCors(options => options.AddPolicy(CorsPolicyName, corsPolicyAction))
                .AddHttpLogging(logging =>
                {
                    logging.LoggingFields = Microsoft.AspNetCore.HttpLogging.HttpLoggingFields.All;
                    logging.RequestBodyLogLimit = 4096;
                    logging.ResponseBodyLogLimit = 4096;
                })
                .AddOcelot(configuration)
                .AddConsul<IpAddressConsulServiceBuilder>();

            if (configurationType == "Consul")
            {
                ocelotBuilder.AddConfigStoredInConsul();
            }

            ocelotBuilder.AddPolly();

            // Configure the HTTP request pipeline.
            var app = builder.Build();
            app
                .UseHttpLogging()
                .UseStaticFiles()
                .UseCors(CorsPolicyName)
                .UseRouting()
                .UseEndpoints(endpoints =>
                {
                    endpoints.MapGet("/", async context =>
                    {
                        var content = app.GetDefaultPageContent();
                        context.Response.Headers?.TryAdd("Content-Type", "text/html");
                        await context.Response.WriteAsync(content);
                    });
                });

            await app.UseOcelot();
            await app.RunAsync();
        }
        catch (Exception ex)
        {
            LogManager.GetCurrentClassLogger().Error(ex, "Ocelot gateway terminated unexpectedly.");
            throw;
        }
        finally
        {
            LogManager.Shutdown();
        }
    }
}
