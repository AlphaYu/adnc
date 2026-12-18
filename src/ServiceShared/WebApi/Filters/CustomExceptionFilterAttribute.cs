using Adnc.Shared;
using Adnc.Infra.Core.Exceptions;
using Adnc.Shared.WebApi.Extensions;

namespace Microsoft.AspNetCore.Mvc.Filters;

/// <summary>
/// Exception interceptor for exceptions with StatusCode >= 500
/// </summary>
public sealed class CustomExceptionFilterAttribute(ILogger<CustomExceptionFilterAttribute> logger, IWebHostEnvironment env) : ExceptionFilterAttribute
{
    public override void OnException(ExceptionContext context)
    {
        var status = 500;
        var exception = context.Exception;
        var correlationId = context.HttpContext.GetCorrelationId();
        var eventId = new EventId(exception.HResult);
        var userContext = context.HttpContext.RequestServices.GetService<UserContext>();
        // var descriptor = context.ActionDescriptor as ControllerActionDescriptor;
        //string className = descriptor.ControllerName;
        //string method = descriptor.ActionName;
        var hostAndPort = context.HttpContext.Request.Host.HasValue ? context.HttpContext.Request.Host.Value : string.Empty;
        var requestUrl = string.Concat(hostAndPort, context.HttpContext.Request.Path);
        var type = string.Concat("https://httpstatuses.com/", status);

        string title;
        string detial;
        if (exception is IAdncException adncException)
        {
            title = "Business exception";
            status = adncException.Status;
            detial = exception.Message;
        }
        else if (exception.Data[ExceptionMetadata.CategoryDataKey] is string domainExceptionCategory &&
                 domainExceptionCategory is ExceptionMetadata.ValidationCategory or ExceptionMetadata.RuleCategory)
        {
            title = "Business exception";
            status = domainExceptionCategory switch
            {
                ExceptionMetadata.ValidationCategory => 520,
                ExceptionMetadata.RuleCategory => 521,
                _ => status
            };
            detial = exception.Message;
        }
        else
        {
            title = env.IsDevelopment() ? exception.Message : "System exception";
            detial = env.IsDevelopment() ? exception.GetDetail() : $"System exception, please contact the administrator (Request ID: {correlationId})";
            logger.LogError(eventId, exception, "{userId}:{requestUrl}", userContext?.Id, requestUrl);
        }
        var problemDetails = new ProblemDetails { Title = title, Detail = detial, Type = type, Status = status };

        context.Result = new ObjectResult(problemDetails) { StatusCode = status };
        context.ExceptionHandled = true;
    }

    public override Task OnExceptionAsync(ExceptionContext context)
    {
        OnException(context);
        return Task.CompletedTask;
    }
}
