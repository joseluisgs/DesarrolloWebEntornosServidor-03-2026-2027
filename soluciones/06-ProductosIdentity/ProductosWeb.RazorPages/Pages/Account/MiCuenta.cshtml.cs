using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ProductosWeb.Shared.Models;

namespace ProductosWeb.RazorPages.Pages.Account;

/// <summary>
/// Zona personal de la visión Razor Pages: el correo con el que se entró y las passkeys
/// guardadas en la cuenta, más los handlers que las crean y las eliminan. Los handlers
/// se llaman desde passkeys.js con el parámetro de handler en la página.
/// El [Authorize] va en la página entera: en Razor Pages la autorización se aplica a
/// la página, no a un handler suelto.
/// </summary>
/// <param name="userManager">Gestor de usuarios: cuenta conectada y passkeys guardadas.</param>
/// <param name="signInManager">Gestor de accesos: opciones y atestación de passkeys.</param>
[Authorize]
public class MiCuentaModel(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager) : PageModel
{
    /// <summary>Passkeys guardadas en la cuenta conectada.</summary>
    public List<UserPasskeyInfo> Passkeys { get; private set; } = [];

    /// <summary>
    /// Pinta la cuenta y sus passkeys.
    /// </summary>
    /// <returns>La propia página, o 302 al acceso si la cookie ya no vale.</returns>
    public async Task<IActionResult> OnGetAsync()
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return RedirectToPage("/Account/Login");
        }

        Passkeys = (await userManager.GetPasskeysAsync(usuario)).ToList();
        return Page();
    }

    /// <summary>
    /// Primer paso de crear una passkey: devuelve las opciones de creación en JSON.
    /// </summary>
    /// <returns>JSON con las opciones WebAuthn para navigator.credentials.create().</returns>
    public async Task<IActionResult> OnPostPasskeyCreationOptionsAsync()
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return NotFound();
        }

        var nombre = usuario.UserName ?? usuario.Email ?? "usuario";

        var opciones = await signInManager.MakePasskeyCreationOptionsAsync(new PasskeyUserEntity
        {
            Id = await userManager.GetUserIdAsync(usuario),
            Name = nombre,
            DisplayName = nombre
        });

        return Content(opciones, "application/json");
    }

    /// <summary>
    /// Segundo paso: recibe la credencial que ha creado el dispositivo, verifica la
    /// atestación y la guarda en AspNetUserPasskeys con AddOrUpdatePasskeyAsync.
    /// </summary>
    /// <param name="credential">Credencial devuelta por el navegador, en JSON.</param>
    /// <returns>JSON con ok y, si falla, el motivo.</returns>
    public async Task<IActionResult> OnPostPasskeyAttestationAsync(string credential)
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return NotFound();
        }

        var resultado = await signInManager.PerformPasskeyAttestationAsync(credential);
        if (!resultado.Succeeded)
        {
            return StatusCode(StatusCodes.Status400BadRequest, new
            {
                ok = false,
                mensaje = resultado.Failure?.Message ?? "No se pudo verificar la passkey"
            });
        }

        // El estado del reto nombra a una cuenta; se comprueba que es la conectada.
        var usuarioId = await userManager.GetUserIdAsync(usuario);
        if (!string.Equals(resultado.UserEntity?.Id, usuarioId, StringComparison.Ordinal))
        {
            return StatusCode(StatusCodes.Status400BadRequest, new
            {
                ok = false,
                mensaje = "La passkey no pertenece a la cuenta que está conectada"
            });
        }

        var guardado = await userManager.AddOrUpdatePasskeyAsync(usuario, resultado.Passkey);
        if (!guardado.Succeeded)
        {
            return StatusCode(StatusCodes.Status400BadRequest, new
            {
                ok = false,
                mensaje = "No se pudo guardar la passkey"
            });
        }

        return new JsonResult(new { ok = true });
    }

    /// <summary>
    /// Elimina una passkey de la cuenta conectada. El id llega en base64url, que es la
    /// forma en que WebAuthn lo maneja en el navegador; la base de datos lo guarda como
    /// bytes y para eso está esta conversión.
    /// </summary>
    /// <param name="id">Identificador de la credencial en base64url.</param>
    /// <returns>302 a la propia página con el aviso en TempData.</returns>
    public async Task<IActionResult> OnPostPasskeyEliminarAsync(string id)
    {
        var usuario = await userManager.GetUserAsync(User);
        if (usuario is null)
        {
            return RedirectToPage("/Account/Login");
        }

        try
        {
            var credencial = DeBase64Url(id);
            var resultado = await userManager.RemovePasskeyAsync(usuario, credencial);
            TempData[resultado.Succeeded ? "Exito" : "Error"] = resultado.Succeeded
                ? "Passkey eliminada"
                : "No se pudo eliminar la passkey";
        }
        catch (FormatException)
        {
            TempData["Error"] = "El identificador de la passkey no es válido";
        }

        return RedirectToPage();
    }

    /// <summary>De base64url (WebAuthn) a los bytes que guarda Identity.</summary>
    private static byte[] DeBase64Url(string id)
    {
        var base64 = id.Replace('-', '+').Replace('_', '/');
        base64 = base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '=');
        return Convert.FromBase64String(base64);
    }
}
