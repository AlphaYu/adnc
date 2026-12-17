namespace Adnc.Modulith.Host;

internal static class Program
{
    internal static async Task Main(string[] args)
    {
        try
        {
            LogManager.Setup().LoadConfigurationFromAppSettings();

            var startAssembly = System.Reflection.Assembly.GetExecutingAssembly();
            var serviceInfo = ServiceInfo.CreateInstance(startAssembly);

            var builder = WebApplication.CreateBuilder(args).AddConfiguration(serviceInfo);
            builder.Services.AddAdnc(serviceInfo, builder.Configuration);

            var app = builder.Build();
            app.UseDefaultFiles();
            app.UseAdnc();

            app.ChangeThreadPoolSettings();

            app.MapGet("/status", async context =>
            {
                var content = serviceInfo.GetDefaultPageContent(app.Services);
                context.Response.ContentType = "text/html";
                await context.Response.WriteAsync(content);
            });

            await app.RunAsync();
        }
        catch (HostAbortedException)
        {
            // EF tooling aborts startup after resolving the application services.
        }
        finally
        {
            LogManager.Shutdown();
        }
    }
}
