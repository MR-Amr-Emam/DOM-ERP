using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DomCoreERP.API.Binders;

public class EmptyStringIntModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);

        // Parameter omitted completely OR sent as empty string (?PageSize=)
        // → do nothing, so PaginationArg keeps its default (20 / 1)!
        if (valueResult == ValueProviderResult.None || string.IsNullOrWhiteSpace(valueResult.FirstValue))
        {
            return Task.CompletedTask;
        }

        if (int.TryParse(valueResult.FirstValue, out var parsed))
        {
            bindingContext.Result = ModelBindingResult.Success(parsed);
        }
        else
        {
            // Still rejects actual garbage like ?PageSize=abc with a clean 400
            bindingContext.ModelState.TryAddModelError(
                bindingContext.ModelName,
                $"The value '{valueResult.FirstValue}' is not a valid integer.");
        }
        return Task.CompletedTask;
    }
}