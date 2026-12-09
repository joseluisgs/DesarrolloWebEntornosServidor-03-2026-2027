namespace ProductosWeb.Shared.Config;

/// <summary>
/// Opciones de la sección <c>App</c> de la configuración.
/// Es la clase tipada que convierte el JSON en un objeto que se inyecta como cualquier
/// otro servicio: una sección, una clase, un objeto. Los tres valores se redefinen por
/// entorno en <c>appsettings.{Entorno}.json</c>, y en desarrollo puede ganarles
/// un secreto de <c>user-secrets</c>.
/// </summary>
public record AppConfig
{
    /// <summary>Mensaje que pinta la vista de configuración; cada entorno trae el suyo.</summary>
    public string Mensaje { get; init; } = "";

    /// <summary>Versión de la aplicación; se define solo en el fichero base.</summary>
    public string Version { get; init; } = "";

    /// <summary>Dato de ejemplo que muestra de qué fichero ha salido el valor.</summary>
    public string Datos { get; init; } = "";
}
