using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ProductosWeb.RazorPages.Pages.Config;

/// <summary>
/// Página de error genérica de producción. Solo llega aquí la reejecución del manejador
/// global: mensaje sin detalles y sin traza, más el ErrorId que el manejador deja en
/// <c>HttpContext.Items</c>.
/// </summary>
public class ErrorModel : PageModel
{
    /// <summary>
    /// No hace nada: la página solo tiene que pintar el aviso genérico y, si la hay,
    /// la referencia del incidente.
    /// </summary>
    public void OnGet()
    {
    }
}
