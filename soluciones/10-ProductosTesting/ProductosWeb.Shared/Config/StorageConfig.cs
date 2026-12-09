namespace ProductosWeb.Shared.Config;

/// <summary>
/// Opciones de la sección <c>Storage</c>: dónde se guardan los ficheros subidos, cuánto
/// pesan como máximo y qué extensiones se admiten. Antes de existir esta clase, el
/// servicio leía la configuración con índices sueltos (<c>Storage:UploadPath</c>, etc.);
/// ahora la sección se liga una sola vez en el arranque y el servicio solo mira su objeto.
/// </summary>
public record StorageConfig
{
    /// <summary>Carpeta de subidas dentro de <c>wwwroot</c>.</summary>
    public string UploadPath { get; init; } = "uploads";

    /// <summary>Techo máximo por fichero, en bytes.</summary>
    public long MaxFileSize { get; init; } = 5242880;

    /// <summary>
    /// Lista blanca de extensiones admitidas.
    /// Nace vacía a propósito: el ConfigurationBinder añade los índices del JSON
    /// (<c>AllowedExtensions:0</c>, <c>AllowedExtensions:1</c>...) a la lista que ya
    /// trae la propiedad, así que con valores por defecto la lista final saldría
    /// duplicada. Si la sección entera falta, la validación al arrancar avisa.
    /// </summary>
    public string[] AllowedExtensions { get; init; } = [];
}
