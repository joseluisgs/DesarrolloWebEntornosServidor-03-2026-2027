using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ProductosWeb.Shared.Binders;

/// <summary>
/// Decide cuándo toca usar <see cref="DecimalModelBinder"/>.
/// Se registra el primero de la lista de enlazadores para que gane al enlace por
/// defecto en toda propiedad decimal (o decimal anulable) de cualquier formulario.
/// </summary>
public class DecimalModelBinderProvider : IModelBinderProvider
{
    /// <inheritdoc />
    public IModelBinder? GetBinder(ModelBinderProviderContext context)
    {
        if (context.Metadata.ModelType == typeof(decimal) ||
            context.Metadata.ModelType == typeof(decimal?))
        {
            return new DecimalModelBinder();
        }

        return null;
    }
}
