using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Adnc.Shared.WebApi.HealthChecks;

public static class HealthCheckResponseWriter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        var result = new
        {
            report.Status,
            report.TotalDuration,
            Entries = report.Entries.ToDictionary(
                item => item.Key,
                item => new
                {
                    item.Value.Data,
                    Description = item.Value.Description ?? item.Value.Exception?.Message,
                    item.Value.Duration,
                    Exception = item.Value.Exception?.Message,
                    item.Value.Status,
                    item.Value.Tags
                })
        };
        return JsonSerializer.SerializeAsync(context.Response.Body, result, Options, context.RequestAborted);
    }
}
