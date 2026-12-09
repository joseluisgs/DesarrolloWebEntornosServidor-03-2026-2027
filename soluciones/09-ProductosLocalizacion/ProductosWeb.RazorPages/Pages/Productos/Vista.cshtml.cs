using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProductosWeb.Shared.Extensions;

namespace ProductosWeb.RazorPages.Pages.Productos;

/// <summary>
/// Guarda la preferencia de vista del catálogo en una cookie y vuelve al listado.
/// Es un GET porque solo cambia una preferencia del navegador, no toca datos; los
/// atributos de la cookie (HttpOnly, SameSite, Expires) los escribe el servidor
/// y el navegador se limita a respetarlos. El código es idéntico al de la acción
/// Vista del controlador MVC.
/// </summary>
public class VistaModel : PageModel
{
    /// <summary>
    /// Escribe la cookie de preferencia y redirige al catálogo.
    /// </summary>
    /// <param name="modo">Modo pedido: tabla o fichas.</param>
    /// <returns>Redirect al catálogo, que ya pintará con el modo nuevo.</returns>
    public IActionResult OnGet(string? modo)
    {
        // Un valor que el servidor no escribió (una cookie manipulada) cae en el modo
        // de por defecto en vez de llegar a la vista.
        var valor = ViewPreference.IsValid(modo) ? modo! : ViewPreference.Default;

        Response.Cookies.Append(ViewPreference.CookieName, valor, new CookieOptions
        {
            HttpOnly = true,
            Expires = DateTimeOffset.UtcNow.AddDays(30),
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });

        return RedirectToPage("/Productos/Index");
    }
}
