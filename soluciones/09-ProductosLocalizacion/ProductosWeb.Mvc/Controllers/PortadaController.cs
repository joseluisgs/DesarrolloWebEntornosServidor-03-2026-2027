using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace ProductosWeb.Mvc.Controllers;

/// <summary>
/// Portada localizada de la visión MVC.
/// Es la página que enseña el tema 22 entero: el mismo texto llega por los dos
/// caminos (el localizador de la vista y el de la lógica), y los formatos de precio,
/// IVA y fecha se piden a la cultura de la petición, nunca a secas.
/// </summary>
/// <param name="localizador">Localizador de cadena del recurso compartido.</param>
public class PortadaController(IStringLocalizer<SharedResource> localizador) : Controller
{
    /// <summary>
    /// Pinta la portada con la cultura activa.
    /// El saludo de la lógica sale del localizador de cadena y la vista pinta el suyo
    /// con el de vistas: los dos apuntan al mismo recurso, así que escriben lo mismo.
    /// </summary>
    /// <returns>Vista de la portada.</returns>
    public IActionResult Index()
    {
        ViewBag.SaludoLogica = localizador["Saludo"];
        ViewBag.Cultura = CultureInfo.CurrentUICulture.Name;
        ViewBag.Precio = 0.21m;

        return View();
    }
}
