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
            app.UseAdnc();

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
        catch (Exception ex)
        {
            Console.WriteLine(ex);
        }
        finally
        {
            LogManager.Shutdown();
        }
    }
}
