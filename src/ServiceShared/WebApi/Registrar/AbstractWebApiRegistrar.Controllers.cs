using System.Text.Json;
using Adnc.Shared.WebApi.Filters;
using FluentValidation;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Adnc.Shared.WebApi.Registrar;

public abstract partial class AbstractWebApiRegistrar
{
    /// <summary>
    /// Registers controllers
    /// Configures System.Text.Json
    /// Registers FluentValidation
    /// Configures ApiBehaviorOptions
    /// </summary>
    protected virtual void AddControllers()
    {
        ValidatorOptions.Global.DefaultClassLevelCascadeMode = CascadeMode.Continue;

        Services
            .AddControllers(options => options.Filters.Add(typeof(CustomExceptionFilterAttribute)))
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new DateTimeConverter());
                options.JsonSerializerOptions.Converters.Add(new DateTimeNullableConverter());
                options.JsonSerializerOptions.Encoder = SystemTextJson.GetAdncDefaultEncoder();
                // Indicates whether comments are allowed, disallowed, or skipped.
                options.JsonSerializerOptions.ReadCommentHandling = JsonCommentHandling.Skip;
                // Serialization settings for dynamic and anonymous types
                options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
                //dynamic
                options.JsonSerializerOptions.DictionaryKeyPolicy = JsonNamingPolicy.CamelCase;
                // Anonymous types
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            });

        Services.AddScoped<FluentValidationActionFilter>();
        Services.Configure<MvcOptions>(options => options.Filters.AddService<FluentValidationActionFilter>());

        Services
            .Configure<ApiBehaviorOptions>(options =>
            {
                // Adjust the response format for parameter validation failures
                // Disable automatic validation
                //options.SuppressModelStateInvalidFilter = true;
                // Format validation messages
                options.InvalidModelStateResponseFactory = (context) =>
                {
                    var problemDetails = new ProblemDetails
                    {
                        Detail = context.ModelState.GetValidationSummary("<br>"),
                        Title = "Invalid parameters",
                        Status = (int)HttpStatusCode.BadRequest,
                        Type = "https://httpstatuses.com/400",
                        Instance = context.HttpContext.Request.Path
                    };

                    return new ObjectResult(problemDetails)
                    {
                        StatusCode = problemDetails.Status
                    };
                };
            });
    }
}
