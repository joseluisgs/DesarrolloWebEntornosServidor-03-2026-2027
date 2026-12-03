using Microsoft.AspNetCore.Mvc.RazorPages;
using ProductosWeb.Shared.Services.Stats;

namespace ProductosWeb.RazorPages.Pages.Rendimiento;

/// <summary>
/// Página de rendimiento del punto 21.
/// Pinta la línea del servicio con caché en memoria: cada petición incrementa su
/// contador y el cálculo solo se repite cuando la entrada caduca. Esta página no
/// lleva <c>OutputCache</c>: tiene que ejecutarse siempre para que los números
/// sigan subiendo.
/// </summary>
/// <param name="estadisticas">Servicio de estadísticas con su caché en memoria.</param>
public class IndexModel(IStatsService estadisticas) : PageModel
{
    /// <summary>Línea que la vista pinta: peticiones y cálculos reales.</summary>
    public string Linea { get; private set; } = "";

    /// <summary>
    /// Ejecuta el servicio una vez (como el laboratorio del punto 21.2.1).
    /// </summary>
    /// <returns>Tarea completada cuando la línea está lista.</returns>
    public async Task OnGetAsync()
    {
        Linea = await estadisticas.GetStatsLineAsync();
    }
}
