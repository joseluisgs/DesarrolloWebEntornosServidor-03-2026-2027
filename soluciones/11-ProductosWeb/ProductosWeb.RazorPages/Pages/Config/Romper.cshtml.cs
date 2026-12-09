using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ProductosWeb.RazorPages.Pages.Config;

/// <summary>
/// Página que lanza una excepción sin controlar a propósito.
/// En Development la pinta la página de error detallada con la traza; en Production la
/// pinta la página genérica, a la que reejecuta el manejador global.
/// </summary>
public class RomperModel : PageModel
{
    /// <summary>
    /// Lanza la excepción. Sin este endpoint no habría forma de medir la página de
    /// error de un entorno frente a la del otro con la misma petición.
    /// </summary>
    public void OnGet() =>
        throw new NullReferenceException("Excepción deliberada para ver la página de error");
}
