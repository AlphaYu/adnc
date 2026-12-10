namespace Adnc.Modulith.Host;

internal sealed class MiddlewareRegistrar(WebApplication app) : AbstractMiddlewareRegistrar(app)
{
    public override void UseAdnc()
    {
        App.Use(async (context, next) =>
        {
            var correlationId = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(correlationId))
            {
                correlationId = context.TraceIdentifier;
            }

            context.Response.Headers["X-Correlation-Id"] = correlationId;

            using (LogManager.Setup().GetLogger(nameof(Program)).PushScopeProperty("CorrelationId", correlationId))
            {
                await next();
            }
        });

        UseWebApiDefault();
    }
}
