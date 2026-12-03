using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProductosWeb.Shared.Infrastructures;
using ProductosWeb.Shared.Models;
using ProductosWeb.Shared.ViewModels;

namespace ProductosWeb.RazorPages.Pages.Account;

/// <summary>
/// Página de acceso de la visión Razor Pages: la misma lógica que el
/// CuentaController de la visión MVC, con los handlers de passkey dentro.
/// Su ruta es /Account/Login, que es exactamente la que espera el LoginPath
/// de la cookie de identidad configurada en AuthenticationConfig.
/// El [AllowAnonymous] va en la página entera: en Razor Pages la autorización
/// se aplica a la página, no a un handler suelto.
/// </summary>
/// <param name="signInManager">Gestor de accesos: claves, salida y passkeys.</param>
/// <param name="userManager">Gestor de usuarios: cuentas y passkeys guardadas.</param>
[AllowAnonymous]
public class LoginModel(
    SignInManager<AppUser> signInManager,
    UserManager<AppUser> userManager) : PageModel
{
    /// <summary>Formulario que se pinta en la vista.</summary>
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    /// <summary>
    /// Pinta el formulario de acceso.
    /// </summary>
    /// <param name="returnUrl">Página que quiso entrar el visitante sin identificarse.</param>
    /// <returns>La propia página.</returns>
    public void OnGet(string? returnUrl = null) =>
        Input.ReturnUrl = returnUrl;

    /// <summary>
    /// Recibe el formulario. PasswordSignInAsync comprueba el hash de la clave contra la
    /// base y, si coincide, escribe la cookie de identidad y devuelve un 302.
    /// </summary>
    /// <returns>302 a la página que se pidió, o la misma página con el error.</returns>
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var resultado = await signInManager.PasswordSignInAsync(
            Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);

        if (resultado.Succeeded)
        {
            return VuelveA(Input.ReturnUrl);
        }

        // Un solo mensaje para correo y clave: decir cuál de los dos falló ayudaría a
        // un atacante a adivinar correos válidos.
        ModelState.AddModelError(string.Empty, resultado.IsLockedOut
            ? "La cuenta está bloqueada por demasiados intentos fallidos"
            : "El correo o la clave no son correctos");

        return Page();
    }

    /// <summary>
    /// Primer paso de entrar con passkey: devuelve las opciones de solicitud en JSON.
    /// Si el visitante ha escrito su correo, solo se piden las passkeys de esa cuenta;
    /// sin correo, el navegador puede ofrecerlas todas (interfaz condicional).
    /// Se llama desde passkeys.js con el parámetro de handler en la URL.
    /// </summary>
    /// <param name="email">Correo escrito en el formulario, si lo hay.</param>
    /// <returns>JSON con las opciones WebAuthn para navigator.credentials.get().</returns>
    public async Task<IActionResult> OnPostPasskeyRequestOptionsAsync(string? email)
    {
        AppUser? usuario = null;

        if (!string.IsNullOrWhiteSpace(email))
        {
            usuario = await userManager.FindByEmailAsync(email) ?? await userManager.FindByNameAsync(email);
        }

        var opciones = await signInManager.MakePasskeyRequestOptionsAsync(usuario);
        return Content(opciones, "application/json");
    }

    /// <summary>
    /// Segundo paso del acceso con passkey: PasskeySignInAsync verifica la firma con la
    /// clave pública guardada y, si es válida, escribe la cookie de identidad como
    /// haría PasswordSignInAsync.
    /// </summary>
    /// <param name="credential">Afirmación devuelta por el navegador, en JSON.</param>
    /// <param name="returnUrl">Página a la que volver tras entrar.</param>
    /// <returns>JSON con ok y el destino, o el motivo del rechazo.</returns>
    public async Task<IActionResult> OnPostPasskeyAssertionAsync(string credential, string? returnUrl = null)
    {
        var resultado = await signInManager.PasskeySignInAsync(credential);

        if (resultado.Succeeded)
        {
            return new JsonResult(new { ok = true, destino = Destino(returnUrl) });
        }

        return StatusCode(StatusCodes.Status401Unauthorized, new
        {
            ok = false,
            mensaje = "La passkey no es válida o ha caducado el reto; vuelve a intentarlo"
        });
    }

    /// <summary>
    /// Solo admite destinos locales: ReturnUrl viene de la query y una URL externa
    /// mandaría al visitante recién identificado a otra web.
    /// </summary>
    /// <param name="returnUrl">Destino pedido.</param>
    /// <returns>Redirect al destino si es local; al catálogo en caso contrario.</returns>
    private IActionResult VuelveA(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToPage("/Productos/Index");

    /// <summary>Versión de <see cref="VuelveA"/> para el destino que devuelve el JSON.</summary>
    private string Destino(string? returnUrl) =>
        Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Content("~/")!;
}
