using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ProductosWeb.Shared.Binders;

/// <summary>
/// Enlazador propio de los decimales del formulario.
/// El enlace por defecto lee el valor con la cultura de la petición: en un equipo en
/// español "3.50" se convierte en 350, porque ahí el punto es el separador de miles.
/// Este enlazador normaliza la coma a punto y parsea siempre con
/// <see cref="CultureInfo.InvariantCulture"/>, de modo que el formulario puede mandar
/// "3,50" o "3.50" y el resultado es el mismo en cualquier equipo.
/// </summary>
public class DecimalModelBinder : IModelBinder
{
    /// <inheritdoc />
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var valueProviderResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);

        if (valueProviderResult == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        // El valor intentado se guarda en el ModelState aunque falle el parseo: sin él,
        // la vista no podría devolver lo que el usuario escribió para que lo corrija.
        bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueProviderResult);

        var value = valueProviderResult.FirstValue;

        if (string.IsNullOrWhiteSpace(value))
        {
            return Task.CompletedTask;
        }

        // Un decimal con coma ("12,50") solo se lee bien si la coma es el separador
        // decimal: se normaliza a punto y se parsea con la cultura invariable.
        if (value.Contains(','))
        {
            value = value.Replace(',', '.');
        }

        var estilos = NumberStyles.AllowDecimalPoint
            | NumberStyles.AllowLeadingWhite
            | NumberStyles.AllowTrailingWhite;

        if (decimal.TryParse(value, estilos, CultureInfo.InvariantCulture, out var resultado))
        {
            bindingContext.Result = ModelBindingResult.Success(resultado);
            return Task.CompletedTask;
        }

        bindingContext.ModelState.TryAddModelError(
            bindingContext.ModelName,
            "El precio debe ser un número válido. Ejemplo: 19.99");

        return Task.CompletedTask;
    }
}
