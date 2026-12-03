using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ProductosWeb.RazorPages.Pages.Account;

/// <summary>
/// Página de aviso para quien llega identificado pero sin permiso: la política EsDueno
/// ha devuelto un Forbid y el esquema de cookies ha aterrizado aquí, porque su
/// AccessDeniedPath apunta a /Account/AccessDenied.
/// </summary>
public class AccessDeniedModel : PageModel
{
    /// <summary>
    /// Pinta el aviso.
    /// </summary>
    /// <returns>La propia página.</returns>
    public void OnGet() { }
}
