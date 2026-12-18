using System.Text;
using System.Text.Encodings.Web;
using Ocelot.Configuration.Repository;

namespace Adnc.Gateway.Ocelot;

public static class ApplicationBuilderExtension
{
    public static string GetDefaultPageContent(this IApplicationBuilder app)
    {
        var configuration = app.ApplicationServices.GetRequiredService<IConfiguration>();
        var env = app.ApplicationServices.GetRequiredService<IWebHostEnvironment>();
        var configurationType = configuration.GetValue<string>("ConfigurationType") ?? "File";
        List<ServiceRouter>? serviceRouters = null;

        if (configurationType == "File")
        {
            serviceRouters = configuration.GetSection("Routes").Get<List<ServiceRouter>>();
        }
        else if (configurationType == "Consul")
        {
            var ocelotConfiguration = app.ApplicationServices
                .GetRequiredService<IInternalConfigurationRepository>()
                .Get();
            serviceRouters = ocelotConfiguration?.Routes
                .Select(route => new ServiceRouter
                {
                    UpstreamPathTemplate = route.UpstreamTemplatePattern?.OriginalValue ?? string.Empty
                })
                .ToList();
        }

        var outputHtml = new StringBuilder(500);
        outputHtml.Append("<div align='center'>");
        outputHtml.Append(@"<a href='https://github.com/alphayu/adnc' target='_blank'><img src='adnc-topics.png'/></a>");
        outputHtml.Append($"<br><br>ASPNETCORE_ENVIRONMENT={env.EnvironmentName}");
        if (serviceRouters is not null)
        {
            outputHtml.Append($"<br>--------------------------------------------------------------------------------------------<br>");
            foreach (var router in serviceRouters)
            {
                if (router.Name.Contains("auth"))
                {
                    continue;
                }

                var path = HtmlEncoder.Default.Encode(router.Path);
                var name = HtmlEncoder.Default.Encode(router.Name);
                outputHtml.Append($"<a href='{path}' target='_blank'>{name}</a>&nbsp;&nbsp;<b>");
            }
        }
        outputHtml.Append($"<br><br>{DateTime.Now}");
        outputHtml.Append("</div>");
        return outputHtml.ToString();
    }
}
