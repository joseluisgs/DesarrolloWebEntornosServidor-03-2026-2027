using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProductosWeb.Shared.Models;

namespace ProductosWeb.RazorPages.Pages.Account;

/// <summary>
/// Página de salida de la visión Razor Pages. Es un POST porque cambia el estado del
/// visitante: SignOutAsync borra la cookie de identidad y Session.Clear() se lleva
/// por delante el carrito, que es otra cosa distinta de la identidad.
/// </summary>
/// <param name="signInManager">Gestor de accesos: emite la cookie de salida.</param>
public class SalirModel(SignInManager<AppUser> signInManager) : PageModel
{
    /// <summary>
    /// Cierra la sesión y manda al visitante al formulario de acceso.
    /// </summary>
    /// <returns>302 a /Account/Login.</returns>
    public async Task<IActionResult> OnPostAsync()
    {
        await signInManager.SignOutAsync();
        HttpContext.Session.Clear();
        return RedirectToPage("/Account/Login");
    }
}
