using Adnc.Shared.WebApi.Middleware;

namespace Adnc.Shared.WebApi.Extensions;

public static class CorrelationIdMiddlewareExtensions
{
    private static readonly object CorrelationIdKey = new();

    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder builder)
        => builder.UseMiddleware<CorrelationIdMiddleware>();

    public static string GetCorrelationId(this HttpContext context)
    {
        return context.Items.TryGetValue(CorrelationIdKey, out var correlationId) && correlationId is string value
            ? value
            : context.TraceIdentifier;
    }

    internal static void SetCorrelationId(this HttpContext context, string correlationId)
    {
        context.Items[CorrelationIdKey] = correlationId;
    }
}
