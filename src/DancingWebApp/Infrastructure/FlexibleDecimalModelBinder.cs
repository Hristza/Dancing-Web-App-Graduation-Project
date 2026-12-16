using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace DancingWebApp.Infrastructure;

// Приема цени и с десетична запетая („12,50“), и с точка („12.50“).
// Без него при българска култура „12.50“ не се разпознава като число.
public class FlexibleDecimalModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var value = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
        if (value == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, value);
        var text = value.FirstValue?.Trim();

        if (string.IsNullOrEmpty(text))
        {
            // Празно поле: за decimal? това е null, а за decimal – грешка „задължително поле“.
            if (bindingContext.ModelMetadata.IsReferenceOrNullableType)
            {
                bindingContext.Result = ModelBindingResult.Success(null);
            }
            return Task.CompletedTask;
        }

        var normalized = text.Replace(" ", string.Empty).Replace(' '.ToString(), string.Empty).Replace(',', '.');
        if (decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
        {
            bindingContext.Result = ModelBindingResult.Success(result);
        }
        else
        {
            bindingContext.ModelState.TryAddModelError(bindingContext.ModelName,
                $"Стойността „{text}“ не е валидно число.");
        }

        return Task.CompletedTask;
    }
}

public class FlexibleDecimalModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        var type = context.Metadata.UnderlyingOrModelType;
        return type == typeof(decimal) ? new FlexibleDecimalModelBinder() : null;
    }
}
