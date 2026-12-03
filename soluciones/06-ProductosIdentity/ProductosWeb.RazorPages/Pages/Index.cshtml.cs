using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ProductosWeb.RazorPages.Pages;

/// <summary>
/// Página raíz de la visión Razor Pages. En MVC la raíz la resuelve la ruta por defecto
/// ({controller}/{action}), pero aquí no hay rutas por defecto: solo páginas, y cada una
/// vive en su fichero. Sin esta, abrir la raíz devolvería un 404; solo redirige.
/// </summary>
public class IndexModel : PageModel
{
    /// <summary>
    /// Redirige la raíz al catálogo.
    /// </summary>
    /// <returns>Redirect a /Productos/Index.</returns>
    public IActionResult OnGet() => RedirectToPage("/Productos/Index");
}
