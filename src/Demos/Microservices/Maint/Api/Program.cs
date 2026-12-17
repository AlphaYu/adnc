using NLog;
using NLog.Web;

namespace Adnc.Demo.Maint.Api;

internal static class Program
{
    internal static async Task Main(string[] args)
    {
        try
        {
            LogManager.Setup().LoadConfigurationFromAppSettings();

            var startAssembly = System.Reflection.Assembly.GetExecutingAssembly();
            var serviceInfo = ServiceInfo.CreateInstance(startAssembly);

            //configuration,logging,webHost(kestrel)
            var builder = WebApplication.CreateBuilder(args).AddConfiguration(serviceInfo);

            //register services
            builder.Services.AddAdnc(serviceInfo, builder.Configuration);

            //create webHost
            var app = builder.Build();

            //register middlewares
            app.UseAdnc();

            //other settings
            app.ChangeThreadPoolSettings()
                .UseRegistrationCenter();

            app.MapGet("/", async context =>
            {
                var content = serviceInfo.GetDefaultPageContent(app.Services);
                context.Response.Headers.TryAdd("Content-Type", "text/html");
                await context.Response.WriteAsync(content);
            });

            await app.RunAsync();
        }
        catch (HostAbortedException)
        {
            // EF tooling aborts startup after resolving the application services.
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            throw;
        }
        finally
        {
            LogManager.Shutdown();
        }
    }
}
