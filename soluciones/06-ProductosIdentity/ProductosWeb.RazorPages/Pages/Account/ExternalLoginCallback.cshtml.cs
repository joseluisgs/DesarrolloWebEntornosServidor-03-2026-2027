using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProductosWeb.Shared.Models;

namespace ProductosWeb.RazorPages.Pages.Account;

/// <summary>
/// Página que recibe el retorno del proveedor OAuth 2.0. Si esa cuenta externa ya
/// estaba asociada (fila en AspNetUserLogins), el segundo acceso entra sin contraseña;
/// si es la primera vez, se crea o se localiza la cuenta por correo, se asocia el acceso
/// y se firma la cookie. Es el equivalente a la acción ExternalLoginCallback del
/// CuentaController de la visión MVC.
/// </summary>
/// <param name="signInManager">Gestor de accesos: firma al usuario y lee el retorno.</param>
/// <param name="userManager">Gestor de usuarios: busca, crea y asocia cuentas.</param>
[AllowAnonymous]
public class ExternalLoginCallbackModel(
    SignInManager<AppUser> signInManager,
    UserManager<AppUser> userManager) : PageModel
{
    /// <summary>
    /// Procesa el retorno del proveedor y deja al visitante identificado.
    /// </summary>
    /// <param name="returnUrl">Página que se pidió antes del reto.</param>
    /// <returns>302 al destino, o al acceso con el error en TempData.</returns>
    public async Task<IActionResult> OnGetAsync(string? returnUrl = null)
    {
        var info = await signInManager.GetExternalLoginInfoAsync();
        if (info is null)
        {
            TempData["Error"] = "El proveedor no devolvió información de acceso";
            return RedirectToPage("/Account/Login");
        }

        // ¿Ya había una cuenta asociada a ese acceso? Entonces, dentro, sin contraseña.
        var existente = await userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
        if (existente is not null)
        {
            await signInManager.SignInAsync(existente, isPersistent: false);
            return VuelveA(returnUrl);
        }

        // Primera vez: la cuenta local nace con el correo que certifica el proveedor.
        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            TempData["Error"] = "El proveedor no devolvió ningún correo";
            return RedirectToPage("/Account/Login");
        }

        var usuario = await userManager.FindByEmailAsync(email);
        if (usuario is null)
        {
            usuario = new AppUser { UserName = email, Email = email, EmailConfirmed = true };
            var creacion = await userManager.CreateAsync(usuario);

            if (!creacion.Succeeded)
            {
                TempData["Error"] = "No se pudo crear la cuenta con el correo del proveedor";
                return RedirectToPage("/Account/Login");
            }
        }

        var vinculo = await userManager.AddLoginAsync(usuario, info);
        if (!vinculo.Succeeded)
        {
            TempData["Error"] = "No se pudo asociar el acceso externo a la cuenta";
            return RedirectToPage("/Account/Login");
        }

        await signInManager.SignInAsync(usuario, isPersistent: false);
        return VuelveA(returnUrl);
    }

    /// <summary>
    /// Solo admite destinos locales: una URL externa mandaría al visitante recién
    /// identificado a otra web.
    /// </summary>
    /// <param name="returnUrl">Destino pedido.</param>
    /// <returns>Redirect al destino si es local; al catálogo en caso contrario.</returns>
    private IActionResult VuelveA(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToPage("/Productos/Index");
}
