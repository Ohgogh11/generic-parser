using GenericParser.Api.Modules.Parsing.Models;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GenericParser.Api.Modules.Parsing.Validation;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class ParseConditionsRequestValidationAttribute : ActionFilterAttribute
{
    public ParseConditionsRequestValidationAttribute()
    {
        Order = -3000;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        var request = context.ActionArguments.Values
            .OfType<ParseConditionsRequest>()
            .SingleOrDefault();

        if (request is null)
        {
            return;
        }

        foreach (var error in ParseConditionsRequestValidator.Validate(request))
        {
            context.ModelState.TryAddModelError(error.Path, error.Message);
        }
    }
}
