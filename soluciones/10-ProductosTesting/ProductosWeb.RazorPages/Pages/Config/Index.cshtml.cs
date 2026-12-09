using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using ProductosWeb.Shared.Config;

namespace ProductosWeb.RazorPages.Pages.Config;

/// <summary>
/// Página de configuración: pinta la sección App resuelta por la pila de fuentes del
/// punto 20 y el valor vigente que entrega <c>IOptionsMonitor</c>. Es la misma lógica
/// que el ConfigController de la visión MVC, enganchada en un PageModel en lugar de en
/// un controlador.
/// </summary>
/// <param name="opciones">Opciones ligeras de la sección App.</param>
/// <param name="vigilante">Vigilancia de las mismas opciones: se actualiza al cambiar el JSON.</param>
/// <param name="entorno">Entorno actual de la aplicación.</param>
/// <param name="registro">Logger de la categoría de la página.</param>
public class IndexModel(
    IOptions<AppConfig> opciones,
    IOptionsMonitor<AppConfig> vigilante,
    IWebHostEnvironment entorno,
    ILogger<IndexModel> registro) : PageModel
{
    /// <summary>Configuración vigente de la sección App, lista para pintar.</summary>
    public AppConfig Config { get; private set; } = new();

    /// <summary>
    /// Mensaje que entregó <c>IOptions</c> en el arranque. Se pinta junto al del
    /// monitor para ver la diferencia: este no cambia al editar el JSON en caliente.
    /// </summary>
    public string MensajeLigado { get; private set; } = "";

    /// <summary>Nombre del entorno activo (Development, Production...).</summary>
    public string Entorno { get; private set; } = "";

    /// <summary>
    /// Reparte los datos de la vista y deja constancia en el log de que la página se
    /// pidió y con qué mensaje resuelto.
    /// </summary>
    public void OnGet()
    {
        Config = vigilante.CurrentValue;
        MensajeLigado = opciones.Value.Mensaje;
        Entorno = entorno.EnvironmentName;

        registro.LogInformation(
            "Configuración vista en {Entorno}: mensaje {Mensaje}",
            Entorno,
            Config.Mensaje);
    }
}
