using FluentValidation.Results;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Localization;

namespace ProductosWeb.Shared.Extensions;

/// <summary>
/// Puente entre el resultado de FluentValidation y el ModelState de ASP.NET Core.
/// El paquete FluentValidation.AspNetCore está sin soporte oficial, así que esta pieza
/// (tres líneas) es la que hace de pegamento, y se ve entera.
/// En el ejemplo 09 esas líneas pasan cada mensaje por el localizador: la frase de
/// FluentValidation hace de clave del recurso compartido de la visión.
/// </summary>
public static class ValidationResultExtensions
{
    /// <summary>
    /// Copia cada fallo del resultado al ModelState, con la clave que la vista espera
    /// (el nombre de la propiedad o la clave anidada, como "Etiquetas[0]"), traduciendo
    /// cada mensaje con el localizador de la visión.
    /// </summary>
    /// <param name="result">Resultado de Validate o ValidateAsync.</param>
    /// <param name="modelState">Diccionario de estado del modelo de la petición.</param>
    /// <param name="localizador">
    /// Localizador del recurso compartido. Su buscador devuelve la traducción si la
    /// frase tiene entrada en el .resx de la cultura activa y la propia frase si no,
    /// así que un mensaje sin traducir nunca se cae.
    /// </param>
    public static void AddToModelState(
        this ValidationResult result,
        ModelStateDictionary modelState,
        IStringLocalizer localizador)
    {
        foreach (var error in result.Errors)
        {
            modelState.AddModelError(error.PropertyName, localizador[error.ErrorMessage].Value);
        }
    }
}
