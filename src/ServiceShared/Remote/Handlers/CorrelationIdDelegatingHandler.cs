using Adnc.Shared;

namespace Adnc.Shared.Remote.Handlers;

public sealed class CorrelationIdDelegatingHandler(IHttpContextAccessor contextAccessor) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var context = contextAccessor.HttpContext;
        if (context is not null)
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

            request.Headers.Remove(GeneralConsts.CorrelationIdHeaderName);
            request.Headers.TryAddWithoutValidation(GeneralConsts.CorrelationIdHeaderName, correlationId);
        }

        return await base.SendAsync(request, cancellationToken);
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
