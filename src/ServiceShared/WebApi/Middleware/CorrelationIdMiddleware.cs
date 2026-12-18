using Adnc.Shared;
using Adnc.Shared.WebApi.Extensions;

namespace Adnc.Shared.WebApi.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        var correlationId = context.Request.Headers[GeneralConsts.CorrelationIdHeaderName].FirstOrDefault();
        if (!IsValidCorrelationId(correlationId))
        {
            correlationId = context.TraceIdentifier;
        }

        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = Guid.NewGuid().ToString("N");
        }

        context.SetCorrelationId(correlationId);
        context.Response.Headers[GeneralConsts.CorrelationIdHeaderName] = correlationId;

        using (logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = correlationId
        }))
        {
            await next(context);
        }
    }

    private static bool IsValidCorrelationId(string? value)
    {
        return !string.IsNullOrWhiteSpace(value)
            && value.Length <= 128
            && value.All(static character => character is >= 'a' and <= 'z'
                or >= 'A' and <= 'Z'
                or >= '0' and <= '9'
                or '-'
                or '_');
    }
}
