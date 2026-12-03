using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProductosWeb.Shared.Infrastructures;
using ProductosWeb.Shared.Models;

namespace ProductosWeb.RazorPages.Pages.Account;

/// <summary>
/// Página que lanza el reto OAuth 2.0 hacia el proveedor, o responde 404 si la puerta
/// no está abierta. Con la puerta cerrada la app ni siquiera conoce el esquema: en
/// lugar de una excepción en caliente, la propia página explica el motivo con un 404
/// y se queda pintando la explicación. Es el equivalente a la acción ExternalLogin del
/// CuentaController de la visión MVC. El [AllowAnonymous] va en la página entera:
/// en Razor Pages la autorización se aplica a la página, no a un handler suelto.
/// </summary>
/// <param name="signInManager">Gestor de accesos: monta las propiedades del reto.</param>
/// <param name="configuration">Configuración para saber qué puertas están abiertas.</param>
[AllowAnonymous]
public class ExternalLoginModel(
    SignInManager<AppUser> signInManager,
    IConfiguration configuration) : PageModel
{
    /// <summary>Proveedor pedido en la URL, tal y como llegó.</summary>
    public string Proveedor { get; private set; } = string.Empty;

    /// <summary>
    /// Motivo del 404 cuando la puerta no se puede usar; null cuando el reto sale bien
    /// y la vista no llega a pintarse (el navegador se va al proveedor).
    /// </summary>
    public string? Motivo { get; private set; }

    /// <summary>
    /// Comprueba la puerta y, si está abierta, devuelve un Challenge: el navegador
    /// recibe un 302 hacia el proveedor con el state y el nonce ya montados.
    /// </summary>
    /// <param name="provider">Proveedor pedido en la URL.</param>
    /// <param name="returnUrl">Página a la que volver tras el proveedor.</param>
    /// <returns>302 al proveedor, o la propia página con el 404 y el motivo.</returns>
    public IActionResult OnGet(string provider, string? returnUrl = null)
    {
        Proveedor = provider;
        Motivo = OAuthConfig.MotivoPuerta(configuration, provider);

        if (Motivo is not null)
        {
            Response.StatusCode = StatusCodes.Status404NotFound;
            return Page();
        }

        var esquema = OAuthConfig.Esquema(provider)!;
        var redirectUrl = Url.Page("/Account/ExternalLoginCallback", new { returnUrl });
        var properties = signInManager.ConfigureExternalAuthenticationProperties(esquema, redirectUrl);

        return Challenge(properties, esquema);
    }
}
