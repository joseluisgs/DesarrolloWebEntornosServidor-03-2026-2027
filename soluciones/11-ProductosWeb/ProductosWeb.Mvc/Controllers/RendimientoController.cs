using Microsoft.AspNetCore.Mvc;
using ProductosWeb.Shared.Services.Stats;

namespace ProductosWeb.Mvc.Controllers;

/// <summary>
/// Página de rendimiento del punto 21.
/// Pinta la línea del servicio con caché en memoria: cada petición incrementa su
/// contador y el cálculo solo se repite cuando la entrada caduca. Esta acción no
/// lleva <c>OutputCache</c>: tiene que ejecutarse siempre para que los números
/// sigan subiendo.
/// </summary>
/// <param name="estadisticas">Servicio de estadísticas con su caché en memoria.</param>
public class RendimientoController(IStatsService estadisticas) : Controller
{
    /// <summary>
    /// Ejecuta el servicio una vez (como el laboratorio del punto 21.2.1) y entrega
    /// la línea a la vista con <c>ViewBag</c>.
    /// </summary>
    /// <returns>La vista con la línea de estadísticas.</returns>
    public async Task<IActionResult> Index()
    {
        ViewBag.Linea = await estadisticas.GetStatsLineAsync();
        return View();
    }
}
