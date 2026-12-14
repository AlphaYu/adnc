using FluentValidation;

namespace Adnc.Shared.WebApi.Filters;

public sealed class FluentValidationActionFilter(IOptions<ApiBehaviorOptions> apiBehaviorOptions) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            var validators = context.HttpContext.RequestServices.GetServices(validatorType).OfType<IValidator>();
            foreach (var validator in validators)
            {
                var validationContextType = typeof(ValidationContext<>).MakeGenericType(argument.GetType());
                var validationContext = (IValidationContext)Activator.CreateInstance(validationContextType, argument)!;
                var validationResult = await validator.ValidateAsync(validationContext, context.HttpContext.RequestAborted);

                foreach (var error in validationResult.Errors)
                {
                    context.ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }
            }
        }

        if (!context.ModelState.IsValid)
        {
            context.Result = apiBehaviorOptions.Value.InvalidModelStateResponseFactory(context);
            return;
        }

        await next();
    }
}
