using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ProductosWeb.Shared.Config;

namespace ProductosWeb.Mvc.Controllers;

/// <summary>
/// Panel de configuración: pinta la sección App tal y como la resuelve la pila de
/// fuentes del punto 20 (base, entorno, secretos y variables de entorno), muestra el
/// valor vigente que vigila <c>IOptionsMonitor</c> y sirve de página de error para
/// producción, a la que reejecuta el manejador global. La ruta <c>Romper</c> lanza una
/// excepción a propósito para medir la página de error de desarrollo frente a la de
/// producción.
/// </summary>
/// <param name="opciones">Opciones ligeras de la sección App: su Valor es el que ganó la pila.</param>
/// <param name="vigilante">Vigilancia de las mismas opciones: se actualiza al cambiar el JSON en caliente.</param>
/// <param name="entorno">Entorno actual de la aplicación (Development, Production...).</param>
/// <param name="registro">Logger de la categoría del controlador.</param>
public class ConfigController(
    IOptions<AppConfig> opciones,
    IOptionsMonitor<AppConfig> vigilante,
    IWebHostEnvironment entorno,
    ILogger<ConfigController> registro) : Controller
{
    /// <summary>
    /// Pinta la configuración vigente de las tres vías: el objeto ligado con
    /// <c>IOptions</c>, el valor que entrega <c>IOptionsMonitor</c> en este momento y el
    /// entorno activo. Si mientras la aplicación corre cambias el JSON de desarrollo,
    /// el valor del monitor cambia solo, sin reiniciar.
    /// </summary>
    /// <returns>Vista con la configuración resuelta.</returns>
    [HttpGet]
    public IActionResult Index()
    {
        // La página de configuración también se registra: ver quién la pidió es el
        // primer paso para depurar qué fuente ganó.
        registro.LogInformation(
            "Configuración vista en {Entorno}: mensaje {Mensaje}",
            entorno.EnvironmentName,
            vigilante.CurrentValue.Mensaje);

        // Los dos objetos de la misma sección, pintados juntos: IOptions se crea una
        // sola vez en el arranque y ya no cambia; IOptionsMonitor entrega el valor
        // vigente y se actualiza al tocarse el JSON mientras la app corre.
        ViewData["MensajeLigado"] = opciones.Value.Mensaje;
        ViewBag.Entorno = entorno.EnvironmentName;
        return View(vigilante.CurrentValue);
    }

    /// <summary>
    /// Lanza una excepción sin controlar para mostrar la página de error.
    /// En Development la pinta la página detallada con la traza; en Production la
    /// pinta <see cref="Error"/>, a la que reejecuta el manejador global conservando
    /// el código 500.
    /// </summary>
    /// <returns>Nunca devuelve: la excepción se propaga.</returns>
    [HttpGet]
    public IActionResult Romper()
    {
        throw new NullReferenceException("Excepción deliberada para ver la página de error");
    }

    /// <summary>
    /// Página de error genérica de producción: mensaje sin detalles, sin traza y sin
    /// datos internos. Solo llega aquí la reejecución del manejador global, que además
    /// deja el ErrorId en <c>HttpContext.Items</c> para que la vista lo pinte.
    /// </summary>
    /// <returns>Vista con el aviso genérico.</returns>
    [HttpGet]
    public IActionResult Error()
    {
        return View();
    }
}
